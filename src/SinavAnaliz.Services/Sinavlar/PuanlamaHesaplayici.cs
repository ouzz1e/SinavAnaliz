namespace SinavAnaliz.Services.Sinavlar;

public record SoruBilgisi(int No, decimal MaxPuan, bool Iptal);

/// <summary>
/// Bir kitapçığın cevap anahtarı.
/// <paramref name="Siralama"/>: bu kitapçıktaki i. sorunun A kitapçığındaki numarası (null → aynı sıra).
/// <paramref name="CokluDogrular"/>: bu kitapçıktaki soru sırasına göre birden fazla doğru şıkkı olan sorular.
/// <paramref name="SikHaritasi"/>: şık sırası farklı sorular (bu kitapçığın soru no → "BACDE": bu kitapçığın şıklarının A'daki harfi).
/// </summary>
public record KitapcikAnahtari(
    string Kitapcik,
    string Cevaplar,
    IReadOnlyDictionary<int, string> CokluDogrular,
    int[]? Siralama,
    IReadOnlyDictionary<int, string>? SikHaritasi = null);

public enum CevapDurumu { Dogru, Yanlis, Bos }

/// <summary>A kitapçığı numarasına göre bir sorunun sonucu. <see cref="Cevap"/> A kitapçığının şık harfiyledir.</summary>
public record SoruSonucu(int SoruNo, string Cevap, CevapDurumu Durum, decimal Puan);

public record PuanlamaSonucu(IReadOnlyList<SoruSonucu> Sorular, decimal Toplam)
{
    public int Dogru => Sorular.Count(s => s.Durum == CevapDurumu.Dogru);
    public int Yanlis => Sorular.Count(s => s.Durum == CevapDurumu.Yanlis);
    public int Bos => Sorular.Count(s => s.Durum == CevapDurumu.Bos);
}

/// <summary>
/// Çoktan seçmeli puanlama. Kitapçık farkı burada çözülür: B kitapçığındaki cevaplar A numarasına
/// çevrilir, böylece soru analizi ve öğrenme çıktısı eşleşmesi tek bir soru numaralandırmasıyla yapılır.
/// </summary>
public static class PuanlamaHesaplayici
{
    public const string Siklar = "ABCDE";

    public static PuanlamaSonucu Puanla(IReadOnlyList<SoruBilgisi> sorular, KitapcikAnahtari anahtar, string? ogrenciCevaplari)
    {
        var cevaplar = (ogrenciCevaplari ?? "").ToUpperInvariant();
        var soruByNo = sorular.ToDictionary(s => s.No);
        var sonuc = new List<SoruSonucu>(sorular.Count);

        for (var konum = 1; konum <= anahtar.Cevaplar.Length; konum++)
        {
            var aNo = anahtar.Siralama?[konum - 1] ?? konum;
            if (!soruByNo.TryGetValue(aNo, out var soru)) continue;

            var verilen = konum <= cevaplar.Length ? cevaplar[konum - 1] : ' ';
            var dogrular = anahtar.CokluDogrular.TryGetValue(konum, out var coklu) ? coklu : anahtar.Cevaplar[konum - 1].ToString();

            CevapDurumu durum;
            if (soru.Iptal) durum = CevapDurumu.Dogru;               // iptal soru herkese tam puan
            else if (!Siklar.Contains(verilen)) durum = CevapDurumu.Bos; // boş, çift işaret (*) vb.
            else durum = dogrular.Contains(verilen) ? CevapDurumu.Dogru : CevapDurumu.Yanlis;

            // Doğruluk bu kitapçığın anahtarıyla bulunur; saklanan cevap A kitapçığının harfine çevrilir ki şık (çeldirici)
            // analizi bütün kitapçıklarda aynı şıkları saysın.
            var aHarfi = verilen;
            if (anahtar.SikHaritasi != null && anahtar.SikHaritasi.TryGetValue(konum, out var harita) && Siklar.IndexOf(verilen) is var i and >= 0 && i < harita.Length)
                aHarfi = harita[i];
            sonuc.Add(new SoruSonucu(aNo, aHarfi.ToString(), durum, durum == CevapDurumu.Dogru ? soru.MaxPuan : 0));
        }

        sonuc.Sort((x, y) => x.SoruNo.CompareTo(y.SoruNo));
        return new PuanlamaSonucu(sonuc, Math.Round(sonuc.Sum(s => s.Puan), 2));
    }

    /// <summary>"7:AB; 12:cd" → {7:"AB", 12:"CD"}. Hatalı parçalar için hata mesajı döner.</summary>
    public static (Dictionary<int, string> Sonuc, string? Hata) CokluDogrulariCoz(string? metin, int soruSayisi)
    {
        var sonuc = new Dictionary<int, string>();
        if (string.IsNullOrWhiteSpace(metin)) return (sonuc, null);

        foreach (var parca in metin.Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var p = parca.Split(':', StringSplitOptions.TrimEntries);
            if (p.Length != 2 || !int.TryParse(p[0], out var no) || no < 1 || no > soruSayisi)
                return (sonuc, $"Çoklu doğru \"{parca}\" anlaşılamadı. Örnek: 7:AB; 12:CD");
            var siklar = new string(p[1].ToUpperInvariant().Where(Siklar.Contains).Distinct().OrderBy(c => c).ToArray());
            if (siklar.Length < 2) return (sonuc, $"{no}. soru için en az iki şık yazın (ör. {no}:AB).");
            sonuc[no] = siklar;
        }
        return (sonuc, null);
    }

    public static string CokluDogrulariYaz(IReadOnlyDictionary<int, string> d) =>
        string.Join("; ", d.OrderBy(x => x.Key).Select(x => $"{x.Key}:{x.Value}"));

    /// <summary>"3,1,2" → [3,1,2]; 1..N'nin bir permütasyonu olmalı. Boş → null (aynı sıra).</summary>
    public static (int[]? Sonuc, string? Hata) SiralamayiCoz(string? metin, int soruSayisi)
    {
        if (string.IsNullOrWhiteSpace(metin)) return (null, null);
        var parcalar = metin.Split([',', ' ', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var secilmeyen = parcalar.Count(x => x == "?");
        if (secilmeyen > 0)
            return (null, $"{secilmeyen} sorunun A kitapçığındaki karşılığı seçilmedi.");
        if (parcalar.Length != soruSayisi)
            return (null, $"Soru sırasında {soruSayisi} sayı olmalı, {parcalar.Length} sayı var.");
        var dizi = new int[soruSayisi];
        for (var i = 0; i < parcalar.Length; i++)
            if (!int.TryParse(parcalar[i], out dizi[i]) || dizi[i] < 1 || dizi[i] > soruSayisi)
                return (null, $"Soru sırasındaki \"{parcalar[i]}\" geçersiz.");
        if (dizi.Distinct().Count() != soruSayisi)
            return (null, "Soru sırasında aynı numara iki kez geçiyor.");
        return (dizi.Select((x, i) => x == i + 1).All(x => x) ? null : dizi, null);
    }

    /// <summary>
    /// "3:BACDE; 7:CAB" → {3:"BACDE", 7:"CAB"}. Her değer ilk n harfin (A, B, C…) bir permütasyonu olmalı; değişmeyen
    /// sorular yazılmaz.
    /// </summary>
    public static (Dictionary<int, string> Sonuc, string? Hata) SikSiralamasiniCoz(string? metin, int soruSayisi)
    {
        var sonuc = new Dictionary<int, string>();
        if (string.IsNullOrWhiteSpace(metin)) return (sonuc, null);
        foreach (var parca in metin.Split([';', ',', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var p = parca.Split(':', StringSplitOptions.TrimEntries);
            if (p.Length != 2 || !int.TryParse(p[0], out var no) || no < 1 || no > soruSayisi)
                return (sonuc, $"Şık sırası \"{parca}\" anlaşılamadı. Örnek: 3:BACDE; 7:CABED");
            var harfler = p[1].ToUpperInvariant().Replace(" ", "");
            if (harfler.Length is < 2 or > 5 || !harfler.OrderBy(c => c).SequenceEqual(Siklar[..harfler.Length]))
                return (sonuc, $"{no}. soru: \"{p[1]}\" şıkların bir sıralaması olmalı (ör. 5 şık için BACDE, her harf bir kez).");
            if (harfler != Siklar[..harfler.Length]) sonuc[no] = harfler;
        }
        return (sonuc, null);
    }

    public static string SikSiralamasiniYaz(IReadOnlyDictionary<int, string> d) =>
        string.Join("; ", d.OrderBy(x => x.Key).Select(x => $"{x.Key}:{x.Value}"));

    /// <summary>"3, 17" → {3, 17}</summary>
    public static (HashSet<int> Sonuc, string? Hata) NumaralariCoz(string? metin, int soruSayisi)
    {
        var sonuc = new HashSet<int>();
        if (string.IsNullOrWhiteSpace(metin)) return (sonuc, null);
        foreach (var p in metin.Split([',', ' ', ';'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (!int.TryParse(p, out var no) || no < 1 || no > soruSayisi)
                return (sonuc, $"İptal soru numarası \"{p}\" geçersiz.");
            sonuc.Add(no);
        }
        return (sonuc, null);
    }
}
