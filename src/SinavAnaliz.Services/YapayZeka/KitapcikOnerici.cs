using System.Text.Json.Nodes;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Services.Dosya;
using SinavAnaliz.Services.Sinavlar;

namespace SinavAnaliz.Services.YapayZeka;

/// <param name="Cevaplar">A kitapçığının cevap anahtarı ("ACBD…").</param>
/// <param name="SoruMetinleri">Kısa soru metinleri (A sırasıyla).</param>
/// <param name="Notlar">Öğretim elemanının kontrol etmesi gereken noktalar (belgede işaretli olmayan, emin olunmayan sorular).</param>
public record AnahtarOnerisi(string Cevaplar, List<string?> SoruMetinleri, List<string> Notlar);

/// <param name="Siralama">Bu kitapçığın i. sorusunun A numarası.</param>
/// <param name="SikSiralamasi">"3:BACDE; …" biçiminde, yalnızca şık sırası değişen sorular.</param>
/// <param name="Cevaplar">A anahtarından ve eşlemeden türetilen bu kitapçığın anahtarı.</param>
public record EslemeOnerisi(string Kitapcik, int[] Siralama, string? SikSiralamasi, string Cevaplar, List<string> Notlar);

/// <summary>
/// Soru kitapçığı belgelerinden yapay zekâyla cevap anahtarı ve kitapçıklar arası soru / şık eşlemesi önerir. Öneriler
/// kaydedilmez; öğretim elemanının ekranına doldurulur, o kontrol edip kaydedince geçerli olur.
/// </summary>
public class KitapcikOnerici(YapayZekaServisi yapayZeka)
{
    private const string Sistem =
        "Sen üniversite sınav kitapçıklarını okuyan dikkatli bir asistansın. Yalnızca istenen JSON'u döndür, açıklama yazma. " +
        "Word belgelerinde otomatik numaralar metne geçmemiş olabilir; soruları ve şıkları belgedeki sırayla say.";

    public async Task<(AnahtarOnerisi? Oneri, string? Hata)> AnahtarAsync(SoruKitapcigi a, CancellationToken iptal)
    {
        var istem = """
            Ekteki A kitapçığındaki çoktan seçmeli soruları sırayla oku. Her soru için şunları ver:
            no (1'den başlayarak), metin (soru kökünün kısa hâli, şıklar hariç, en fazla 300 karakter), sikSayisi, dogru (doğru şıkkın harfi),
            kaynak ("belge": doğru şık belgede işaretli ya da belgenin sonundaki cevap anahtarında yazılı; "cozum": soruyu sen çözdün),
            emin (true/false).
            JSON: {"sorular":[{"no":1,"metin":"...","sikSayisi":5,"dogru":"C","kaynak":"belge","emin":true}]}
            """;
        var (metin, hata) = await yapayZeka.UretAsync(new YapayZekaIstegi(Sistem, istem, Json: true) { Ekler = [Ek("A KİTAPÇIĞI:", a)] }, iptal);
        if (metin == null) return (null, hata);

        var sorular = YapayZekaServisi.JsonAyikla(metin)?["sorular"]?.AsArray();
        if (sorular == null || sorular.Count == 0) return (null, "Yapay zekâ kitapçıktaki soruları okuyamadı. Anahtarı elle girin.");

        var cevaplar = new char[sorular.Count];
        var metinler = new List<string?>();
        var notlar = new List<string>();
        var cozulen = new List<int>();
        for (var i = 0; i < sorular.Count; i++)
        {
            var s = sorular[i];
            var dogru = (Deger(s, "dogru") ?? "").Trim().ToUpperInvariant();
            cevaplar[i] = dogru.Length == 1 && PuanlamaHesaplayici.Siklar.Contains(dogru[0]) ? dogru[0] : '?';
            metinler.Add(Deger(s, "metin"));
            if (cevaplar[i] == '?') notlar.Add($"{i + 1}. sorunun doğru şıkkı bulunamadı; elle seçin.");
            else if (Deger(s, "kaynak") != "belge" || Deger(s, "emin") is "false" or "False") cozulen.Add(i + 1);
        }
        if (cozulen.Count > 0)
            notlar.Insert(0, $"Şu soruların doğru şıkkı belgede işaretli değildi, yapay zekâ çözerek önerdi; mutlaka kontrol edin: {string.Join(", ", cozulen)}.");
        return (new AnahtarOnerisi(new string(cevaplar), metinler, notlar), null);
    }

    public async Task<(EslemeOnerisi? Oneri, string? Hata)> EslemeAsync(SoruKitapcigi a, SoruKitapcigi x, string aAnahtari, CancellationToken iptal)
    {
        var k = x.Kitapcik;
        var istem = $$"""
            İki belge aynı sınavın farklı kitapçıkları: A ve {{k}}. Soruların ve şıkların sırası kitapçıklar arasında farklı olabilir.
            {{k}} kitapçığındaki her soru için (no 1'den başlayarak):
            aNo: aynı sorunun A kitapçığındaki numarası,
            siklar: {{k}} kitapçığındaki A, B, C… şıklarının içeriğinin A kitapçığında hangi harfte olduğu, sırayla
            (ör. {{k}}'nin A şıkkı A kitapçığında C, B şıkkı A, C şıkkı B ise "CAB…"; şık sırası aynıysa "ABCDE").
            JSON: {"sorular":[{"no":1,"aNo":14,"siklar":"CABDE"}]}
            """;
        var (metin, hata) = await yapayZeka.UretAsync(new YapayZekaIstegi(Sistem, istem, Json: true)
        {
            Ekler = [Ek("A KİTAPÇIĞI:", a), Ek($"{k} KİTAPÇIĞI:", x)]
        }, iptal);
        if (metin == null) return (null, hata);

        var sorular = YapayZekaServisi.JsonAyikla(metin)?["sorular"]?.AsArray();
        var n = aAnahtari.Length;
        if (sorular == null || sorular.Count != n)
            return (null, $"Yapay zekâ {k} kitapçığında {sorular?.Count ?? 0} soru buldu, A'da {n} soru var. Eşlemeyi elle yapın.");

        var siralama = new int[n];
        var siklar = new Dictionary<int, string>();
        var notlar = new List<string>();
        for (var i = 0; i < n; i++)
        {
            var aNo = int.TryParse(Deger(sorular[i], "aNo"), out var no) ? no : 0;
            if (aNo < 1 || aNo > n || siralama.Contains(aNo))
                return (null, $"Yapay zekânın {k} kitapçığı için önerdiği soru eşlemesi tutarsız ({i + 1}. soru). Eşlemeyi elle yapın.");
            siralama[i] = aNo;
            var harita = (Deger(sorular[i], "siklar") ?? "").ToUpperInvariant().Replace(" ", "");
            var gecerli = harita.Length is >= 2 and <= 5 && harita.OrderBy(c => c).SequenceEqual(PuanlamaHesaplayici.Siklar[..harita.Length]);
            if (!gecerli) notlar.Add($"{k} {i + 1}. soru: şık eşlemesi okunamadı, aynı sıra varsayıldı.");
            else if (harita != PuanlamaHesaplayici.Siklar[..harita.Length]) siklar[i + 1] = harita;
        }

        // Bu kitapçığın anahtarı: A'daki doğru şıkkın bu kitapçıktaki harfi.
        var cevaplar = new char[n];
        for (var i = 0; i < n; i++)
        {
            var dogruA = aAnahtari[siralama[i] - 1];
            cevaplar[i] = siklar.TryGetValue(i + 1, out var h) && h.IndexOf(dogruA) is var j and >= 0 ? PuanlamaHesaplayici.Siklar[j] : dogruA;
        }
        return (new EslemeOnerisi(k, siralama, siklar.Count > 0 ? PuanlamaHesaplayici.SikSiralamasiniYaz(siklar) : null, new string(cevaplar), notlar), null);
    }

    /// <summary>
    /// Her sorunun hangi öğrenme çıktılarını ölçtüğünü önerir. Soru içeriği A kitapçığı belgesinden, belge yoksa kayıtlı soru
    /// metinlerinden okunur. Dönen sözlük: soru no → çıktı Id'leri; notlar öğretim elemanına gösterilir.
    /// </summary>
    public async Task<(Dictionary<int, List<int>>? Oneri, List<string> Notlar, string? Hata)> CiktiEslemesiAsync(
        SoruKitapcigi? a, IReadOnlyList<(int No, string? Metin, bool Iptal)> sorular, IReadOnlyList<(int Id, string Kod, string Aciklama)> ciktilar,
        CancellationToken iptal)
    {
        if (a == null && sorular.All(s => string.IsNullOrWhiteSpace(s.Metin)))
            return (null, [], "Soru içeriği yok: önce Cevap anahtarı adımında A kitapçığının belgesini yükleyin.");

        var istem = new System.Text.StringBuilder();
        istem.AppendLine("Dersin öğrenme çıktıları:");
        foreach (var c in ciktilar) istem.AppendLine($"- {c.Kod}: {c.Aciklama}");
        istem.AppendLine();
        istem.AppendLine($"Sınavda {sorular.Count} soru var. Her soru için, sorunun ölçtüğü öğrenme çıktılarını (genellikle 1, en fazla 2) seç.");
        if (a == null)
        {
            istem.AppendLine("Soru metinleri:");
            foreach (var s in sorular) istem.AppendLine($"{s.No}. {s.Metin}");
        }
        else istem.AppendLine("Sorular ekteki A kitapçığındadır (sırayla numaralı).");
        istem.AppendLine("""JSON: {"sorular":[{"no":1,"ciktilar":["ÖÇ2"],"gerekce":"kısa gerekçe"}]}""");

        var (metin, hata) = await yapayZeka.UretAsync(new YapayZekaIstegi(Sistem, istem.ToString(), Json: true)
        {
            Ekler = a == null ? [] : [Ek("A KİTAPÇIĞI:", a)]
        }, iptal);
        if (metin == null) return (null, [], hata);

        var dizi = YapayZekaServisi.JsonAyikla(metin)?["sorular"]?.AsArray();
        if (dizi == null || dizi.Count == 0) return (null, [], "Yapay zekâ eşleştirme önerisi üretemedi. Eşleştirmeyi elle yapın.");

        var kodlar = ciktilar.ToDictionary(c => c.Kod.Replace(" ", "").ToUpperInvariant(), c => c.Id);
        var oneri = new Dictionary<int, List<int>>();
        var notlar = new List<string>();
        foreach (var s in dizi)
        {
            if (!int.TryParse(Deger(s, "no"), out var no) || sorular.All(x => x.No != no)) continue;
            var secilen = (s?["ciktilar"]?.AsArray() ?? []).Select(x => x?.ToString().Replace(" ", "").ToUpperInvariant() ?? "")
                .Where(kodlar.ContainsKey).Select(k => kodlar[k]).Distinct().ToList();
            if (secilen.Count > 0) oneri[no] = secilen;
        }
        var bos = sorular.Where(s => !s.Iptal && !oneri.ContainsKey(s.No)).Select(s => s.No).ToList();
        if (bos.Count > 0) notlar.Add($"Şu sorular için öneri yok, elle işaretleyin: {string.Join(", ", bos)}.");
        if (sorular.Count != dizi.Count) notlar.Add($"Yapay zekâ belgede {dizi.Count} soru buldu, sınavda {sorular.Count} soru var; eşleşmeleri dikkatle kontrol edin.");
        return (oneri, notlar, null);
    }

    private static YapayZekaEki Ek(string etiket, SoruKitapcigi b) =>
        BelgeMetni.DosyaOlarakOkunur(b.IcerikTuru) ? new YapayZekaEki(etiket, b.Icerik, b.IcerikTuru, null) : new YapayZekaEki(etiket, null, null, b.Metin ?? "");

    private static string? Deger(JsonNode? n, string ad) =>
        n?[ad] is JsonValue v && v.TryGetValue<string>(out var s) ? s : n?[ad]?.ToString();
}
