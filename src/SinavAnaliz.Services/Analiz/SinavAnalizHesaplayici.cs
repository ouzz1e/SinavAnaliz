namespace SinavAnaliz.Services.Analiz;

// ---------- Girdiler ----------

public record AnalizSorusu(int No, decimal MaxPuan, bool Iptal, string? DogruSik, IReadOnlyList<int> CiktiIdleri);

/// <summary>Bir öğrencinin soru puanları (soru no → puan ve işaretlediği şık; açık uçluda şık yok).</summary>
public record AnalizOgrencisi(int OgrenciId, decimal Toplam, IReadOnlyDictionary<int, (decimal Puan, string? Cevap)> Sorular);

public record AnalizCiktisi(int Id, string Kod, string Aciklama);

// ---------- Çıktılar ----------

public record GenelIstatistik(
    int Katilan, int Girmeyen,
    decimal Ortalama, decimal Medyan, decimal StdSapma, decimal EnDusuk, decimal EnYuksek,
    int[] Dagilim);   // 10 aralık: 0–9, 10–19, … 90–100

public record SoruAnalizi(
    int No, decimal MaxPuan, bool Iptal,
    decimal OrtalamaPuan,
    decimal Guclik,              // p: ortalama puan / max puan (çoktan seçmelide doğru oranı)
    decimal? AyirtEdicilik,      // D: üst %27 − alt %27
    string GuclukYorumu,
    string? AyirtEdicilikYorumu,
    string? DogruSik,
    IReadOnlyDictionary<string, int>? SikDagilimi,   // "A".."E", "Boş"
    string? Uyari,
    IReadOnlyList<int> CiktiIdleri);

public record CiktiAnalizi(
    int Id, string Kod, string Aciklama,
    IReadOnlyList<int> Sorular,
    decimal? Basari,             // 0–100; ölçen soru yoksa null
    decimal? EsigiGecenOrani,    // bu çıktıda eşiği geçen öğrencilerin yüzdesi
    bool? Saglandi);

public record SinavAnalizi(GenelIstatistik Genel, List<SoruAnalizi> Sorular, List<CiktiAnalizi> Ciktilar, int Esik, List<string> Bulgular);

/// <summary>
/// Sınav analizi: genel istatistik, madde (soru) analizi ve öğrenme çıktısı başarısı.
/// Formüller (bkz. docs/01-Arastirma.md §3):
///   güçlük p = ortalama puan / max puan
///   ayırt edicilik D = üst %27 grubun p'si − alt %27 grubun p'si (toplam puana göre sıralı)
///   ÖÇ başarısı = Σ(çıktıyı ölçen sorulardan alınan puan) / Σ(bu soruların max puanı) × 100
/// İptal edilen sorular analizden çıkarılır.
/// </summary>
public static class SinavAnalizHesaplayici
{
    /// <summary>D'nin anlamlı olması için gereken en az katılımcı.</summary>
    public const int AyirtEdicilikIcinEnAz = 10;

    public static SinavAnalizi Hesapla(
        IReadOnlyList<AnalizSorusu> sorular,
        IReadOnlyList<AnalizOgrencisi> katilanlar,
        int girmeyen,
        IReadOnlyList<AnalizCiktisi> ciktilar,
        int esik,
        bool coktanSecmeli)
    {
        var genel = GenelHesapla(katilanlar, girmeyen);
        var soruAnalizleri = sorular.OrderBy(s => s.No).Select(s => SoruHesapla(s, katilanlar, coktanSecmeli)).ToList();
        var ciktiAnalizleri = ciktilar.Select(c => CiktiHesapla(c, sorular, katilanlar, esik)).ToList();
        var bulgular = Bulgular(genel, soruAnalizleri, ciktiAnalizleri, esik);
        return new SinavAnalizi(genel, soruAnalizleri, ciktiAnalizleri, esik, bulgular);
    }

    public static GenelIstatistik GenelHesapla(IReadOnlyList<AnalizOgrencisi> katilanlar, int girmeyen)
    {
        var puanlar = katilanlar.Select(k => k.Toplam).OrderBy(p => p).ToList();
        var dagilim = new int[10];
        foreach (var p in puanlar) dagilim[Math.Clamp((int)(p / 10), 0, 9)]++;
        if (puanlar.Count == 0) return new GenelIstatistik(0, girmeyen, 0, 0, 0, 0, 0, dagilim);

        var ort = puanlar.Average();
        var medyan = puanlar.Count % 2 == 1
            ? puanlar[puanlar.Count / 2]
            : (puanlar[puanlar.Count / 2 - 1] + puanlar[puanlar.Count / 2]) / 2;
        var std = puanlar.Count > 1
            ? (decimal)Math.Sqrt((double)puanlar.Sum(p => (p - ort) * (p - ort)) / (puanlar.Count - 1))
            : 0;

        return new GenelIstatistik(puanlar.Count, girmeyen, ort, Yuvarla(medyan), Yuvarla(std), puanlar[0], puanlar[^1], dagilim);
    }

    public static SoruAnalizi SoruHesapla(AnalizSorusu s, IReadOnlyList<AnalizOgrencisi> katilanlar, bool coktanSecmeli)
    {
        var ciktiIdleri = s.CiktiIdleri;
        if (s.Iptal || katilanlar.Count == 0 || s.MaxPuan == 0)
            return new SoruAnalizi(s.No, s.MaxPuan, s.Iptal, 0, 0, null, s.Iptal ? "İptal" : "—", null, s.DogruSik, null,
                s.Iptal ? "İptal edildi; analize katılmaz." : null, ciktiIdleri);

        decimal Oran(AnalizOgrencisi o) => o.Sorular.TryGetValue(s.No, out var x) ? x.Puan / s.MaxPuan : 0;

        var ortalama = katilanlar.Average(o => o.Sorular.TryGetValue(s.No, out var x) ? x.Puan : 0);
        var p = Yuvarla(ortalama / s.MaxPuan, 3);

        decimal? d = null;
        if (katilanlar.Count >= AyirtEdicilikIcinEnAz)
        {
            var sirali = katilanlar.OrderByDescending(o => o.Toplam).ToList();
            var n = Math.Max(1, (int)Math.Round(sirali.Count * 0.27, MidpointRounding.AwayFromZero));
            d = Yuvarla(sirali.Take(n).Average(Oran) - sirali.TakeLast(n).Average(Oran), 3);
        }

        Dictionary<string, int>? siklar = null;
        string? uyari = null;
        if (coktanSecmeli)
        {
            siklar = "ABCDE".Select(c => c.ToString()).ToDictionary(c => c, _ => 0);
            siklar["Boş"] = 0;
            foreach (var o in katilanlar)
            {
                var c = o.Sorular.TryGetValue(s.No, out var x) ? x.Cevap : null;
                siklar[c != null && siklar.ContainsKey(c) && c != "Boş" ? c : "Boş"]++;
            }
            if (s.DogruSik != null && siklar.TryGetValue(s.DogruSik, out var dogruSayisi))
            {
                var enCokYanlis = siklar.Where(x => x.Key != s.DogruSik && x.Key != "Boş").MaxBy(x => x.Value);
                if (enCokYanlis.Value > dogruSayisi)
                    uyari = $"{enCokYanlis.Key} şıkkı doğru cevaptan ({s.DogruSik}) daha çok seçilmiş; soruyu ve anahtarı kontrol edin.";
            }
        }
        if (uyari == null && d < 0)
            uyari = "Ayırt edicilik negatif: düşük puanlı öğrenciler bu soruyu daha çok doğru yapmış; soruyu ve anahtarı kontrol edin.";

        return new SoruAnalizi(s.No, s.MaxPuan, false, Yuvarla(ortalama), p, d, GuclukYorumu(p), d == null ? null : AyirtEdicilikYorumu(d.Value),
            s.DogruSik, siklar, uyari, ciktiIdleri);
    }

    public static CiktiAnalizi CiktiHesapla(AnalizCiktisi c, IReadOnlyList<AnalizSorusu> sorular, IReadOnlyList<AnalizOgrencisi> katilanlar, int esik)
    {
        var olcenler = sorular.Where(s => !s.Iptal && s.CiktiIdleri.Contains(c.Id)).ToList();
        var soruNolari = olcenler.Select(s => s.No).OrderBy(n => n).ToList();
        var maxToplam = olcenler.Sum(s => s.MaxPuan);
        if (olcenler.Count == 0 || katilanlar.Count == 0 || maxToplam == 0)
            return new CiktiAnalizi(c.Id, c.Kod, c.Aciklama, soruNolari, null, null, null);

        decimal OgrenciBasarisi(AnalizOgrencisi o) =>
            olcenler.Sum(s => o.Sorular.TryGetValue(s.No, out var x) ? x.Puan : 0) / maxToplam * 100;

        var basari = Yuvarla(katilanlar.Average(OgrenciBasarisi), 1);
        var gecen = Yuvarla(katilanlar.Count(o => OgrenciBasarisi(o) >= esik) * 100m / katilanlar.Count, 1);
        return new CiktiAnalizi(c.Id, c.Kod, c.Aciklama, soruNolari, basari, gecen, basari >= esik);
    }

    /// <summary>Hocaya yönelik, kural tabanlı kısa bulgular (yapay zekâ yokken de rapora girer).</summary>
    public static List<string> Bulgular(GenelIstatistik g, List<SoruAnalizi> sorular, List<CiktiAnalizi> ciktilar, int esik)
    {
        var b = new List<string>();
        if (g.Katilan == 0) return b;

        foreach (var c in ciktilar.Where(c => c.Saglandi == false).OrderBy(c => c.Basari))
        {
            var zayifSorular = sorular.Where(s => c.Sorular.Contains(s.No) && s.Guclik < 0.5m).Select(s => s.No).ToList();
            b.Add($"{c.Kod} ({c.Aciklama}) başarısı %{c.Basari:0.#} ile %{esik} eşiğinin altında"
                  + (zayifSorular.Count > 0 ? $"; özellikle {string.Join(", ", zayifSorular)}. soru{(zayifSorular.Count > 1 ? "lar" : "")} düşük." : ".")
                  + " Bu konuda ek uygulama ve soru çözümü yapılması önerilir.");
        }
        foreach (var c in ciktilar.Where(c => c.Basari == null))
            b.Add($"{c.Kod} bu sınavda hiçbir soruyla ölçülmemiş.");

        var cokZor = sorular.Where(s => !s.Iptal && s.Guclik <= 0.20m).Select(s => s.No).ToList();
        if (cokZor.Count > 0) b.Add($"Çok zor sorular (doğru oranı ≤ %20): {string.Join(", ", cokZor)}.");

        var kontrol = sorular.Where(s => s.Uyari != null && !s.Iptal).Select(s => s.No).ToList();
        if (kontrol.Count > 0) b.Add($"Anahtar veya soru kökü kontrol edilmesi önerilen sorular: {string.Join(", ", kontrol)}.");

        var zayifAyirt = sorular.Where(s => s.AyirtEdicilik is >= 0 and < 0.20m).Select(s => s.No).ToList();
        if (zayifAyirt.Count > 0) b.Add($"Ayırt ediciliği zayıf (D < 0,20) sorular: {string.Join(", ", zayifAyirt)} — sonraki sınavlarda gözden geçirilmeli.");

        if (ciktilar.Count > 0 && ciktilar.All(c => c.Saglandi == true))
            b.Add($"Bu sınavda ölçülen tüm öğrenme çıktıları %{esik} eşiğinin üzerinde.");
        return b;
    }

    /// <summary>Güçlük aralıkları (MSKÜ madde analizi kılavuzu).</summary>
    public static string GuclukYorumu(decimal p) => p switch
    {
        <= 0.20m => "Çok zor",
        <= 0.40m => "Zor",
        <= 0.60m => "Orta",
        <= 0.80m => "Kolay",
        _ => "Çok kolay"
    };

    public static string AyirtEdicilikYorumu(decimal d) => d switch
    {
        < 0 => "Negatif",
        < 0.20m => "Zayıf",
        < 0.30m => "Düzeltilmeli",
        < 0.40m => "İyi",
        _ => "Çok iyi"
    };

    private static decimal Yuvarla(decimal x, int basamak = 2) => Math.Round(x, basamak, MidpointRounding.AwayFromZero);
}
