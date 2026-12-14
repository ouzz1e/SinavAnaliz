using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace SinavAnaliz.Services.Bologna;

/// <param name="Calisma">"Ara Sınav", "Final", "Proje", "Ödev"...</param>
/// <param name="YariyilIciPay">Yarıyıl içi katkı payı (%).</param>
/// <param name="YariyilSonuPay">Yarıyıl sonu katkı payı (%).</param>
public record BolognaDegerlendirme(string Calisma, int YariyilIciSayi, int YariyilIciPay, int YariyilSonuSayi, int YariyilSonuPay);

public record BolognaDers(
    string Kod,
    string Ad,
    int? Akts,
    string? Dil,
    string? Koordinator,
    string? Amac,
    IReadOnlyList<string> Ciktilar,
    IReadOnlyList<BolognaDegerlendirme> Degerlendirme);

/// <summary>Ders planındaki bir satır: dersin kataloğa aktarılan bilgileri.</summary>
/// <param name="Sinif">1–4. sınıf.</param>
/// <param name="Bahar">Dersin okutulduğu yarıyıl: false = güz, true = bahar.</param>
/// <param name="Zorunlu">"Normal Ders (Zorunlu)" ise true, "Seçmeli Ders" ise false.</param>
public record BolognaPlanDersi(string Kod, string Ad, int? Sinif, bool? Bahar, bool Zorunlu, int? Akts, string? Koordinator, string? Dil, string? Anahtar);

/// <summary>
/// Selçuk Üniversitesi Bologna sisteminin (bolognayeni.selcuk.edu.tr) sayfalarını okur. Ağ işi yapmaz; yalnızca HTML'i
/// çözer, böylece sayfa yapısı değişirse testlerle hemen fark edilir.
///   Ders planı sayfası: her ders satırında <c>td.course-code</c> ve ayrıntıyı açan <c>a[data-hash]</c>.
///   Ders ayrıntısı: başlık tablosu (Ders Adı, Dersin Kodu, AKTS) ve gri başlıklı bölümler ("Ders Öğrenim Çıktıları"...).
/// </summary>
public static partial class BolognaOkuyucu
{
    private static readonly HtmlParser Ayristirici = new();

    /// <summary>
    /// Ders planı sayfasının tamamı: sınıf ("1. Sınıf") ve yarıyıl ("Güz Dönemi") başlıklarının altındaki tablolarda
    /// Kod · Ders Adı · Koordinatör · AKTS · Tip · Dil sütunları. Aynı kod iki kez geçerse ilki alınır.
    /// </summary>
    public static List<BolognaPlanDersi> DersPlaniniOku(string html)
    {
        var belge = Ayristirici.ParseDocument(html);
        var sonuc = new List<BolognaPlanDersi>();
        var gorulen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int? sinif = null;
        bool? bahar = null;
        foreach (var e in belge.QuerySelectorAll("div.card-header, div.bg-light, td.course-code"))
        {
            if (e.LocalName == "div")
            {
                var metin = Temiz(e.TextContent);
                if (SinifKalibi().Match(metin) is { Success: true } m) { sinif = int.Parse(m.Groups[1].Value); bahar = null; }
                else if (metin.Contains("Güz", StringComparison.OrdinalIgnoreCase)) bahar = false;
                else if (metin.Contains("Bahar", StringComparison.OrdinalIgnoreCase)) bahar = true;
                continue;
            }

            var kod = Temiz(e.TextContent);
            var hucreler = e.ParentElement?.Children.Where(c => c.LocalName == "td").ToList() ?? [];
            if (kod.Length == 0 || hucreler.Count < 5 || !gorulen.Add(kod)) continue;
            string? Hucre(int i) => i < hucreler.Count && Temiz(hucreler[i].TextContent) is { Length: > 0 } x ? x : null;

            sonuc.Add(new BolognaPlanDersi(
                kod,
                Hucre(1) ?? kod,
                sinif,
                bahar,
                (Hucre(4) ?? "").Contains("Zorunlu", StringComparison.OrdinalIgnoreCase),
                int.TryParse(Hucre(3), out var akts) ? akts : null,
                Hucre(2),
                Hucre(5),
                hucreler[1].QuerySelector("a[data-hash]")?.GetAttribute("data-hash")));
        }
        return sonuc;
    }

    /// <summary>Ders planı sayfası → ders kodu → ayrıntı anahtarı (hash).</summary>
    public static Dictionary<string, string> DersListesiniOku(string html)
    {
        var belge = Ayristirici.ParseDocument(html);
        var sonuc = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var hucre in belge.QuerySelectorAll("td.course-code"))
        {
            var kod = Temiz(hucre.TextContent);
            var hash = hucre.ParentElement?.QuerySelector("a[data-hash]")?.GetAttribute("data-hash");
            if (kod.Length > 0 && !string.IsNullOrEmpty(hash)) sonuc.TryAdd(kod, hash);
        }
        return sonuc;
    }

    /// <summary>Ders ayrıntısı HTML'i → ders bilgileri. Ders adı ya da kodu bulunamazsa sayfa yapısı değişmiş demektir.</summary>
    public static BolognaDers DersAyrintisiniOku(string html)
    {
        var belge = Ayristirici.ParseDocument(html);

        // Başlık tablosu: "Ders Adı" satırı, ardından "Dönem | Dersin Kodu | ... | AKTS" başlıkları ve değerleri.
        var ad = SonrakiHucre(belge, "Ders Adı");
        string? kod = null;
        int? akts = null;
        var baslikSatiri = belge.QuerySelectorAll("tr").FirstOrDefault(tr => tr.QuerySelectorAll("th").Any(th => Esit(th.TextContent, "Dersin Kodu")));
        if (baslikSatiri?.NextElementSibling is { } degerSatiri)
        {
            var basliklar = baslikSatiri.QuerySelectorAll("th").Select(th => Temiz(th.TextContent)).ToList();
            var degerler = degerSatiri.QuerySelectorAll("td").Select(td => Temiz(td.TextContent)).ToList();
            string? Deger(Func<string, bool> uygun) => basliklar.FindIndex(b => uygun(b)) is var i && i >= 0 && i < degerler.Count ? degerler[i] : null;
            kod = Deger(b => b.Equals("Dersin Kodu", StringComparison.OrdinalIgnoreCase));
            akts = int.TryParse(Deger(b => b.Contains("AKTS", StringComparison.OrdinalIgnoreCase)), out var a) ? a : null;
        }

        if (string.IsNullOrEmpty(ad) || string.IsNullOrEmpty(kod))
            throw new FormatException("Bologna ders sayfasında ders adı veya kodu bulunamadı; sayfanın yapısı değişmiş olabilir.");

        var ciktilar = BolumTablosu(belge, "Ders Öğrenim Çıktıları")?
            .QuerySelectorAll("tbody tr")
            .Select(tr => tr.QuerySelectorAll("td").LastOrDefault())
            // Bazı derslerde Türkçe metnin altında ayrı bir div'de İngilizce çevirisi var; ilk div Türkçe metindir.
            .Select(td => Temiz((td?.QuerySelector("div") ?? td)?.TextContent ?? ""))
            .Where(s => s.Length > 0)
            .ToList() ?? [];

        var degerlendirme = new List<BolognaDegerlendirme>();
        foreach (var tr in BolumTablosu(belge, "Ders Değerlendirme Sistemi")?.QuerySelectorAll("tbody tr") ?? Enumerable.Empty<IElement>())
        {
            var h = tr.QuerySelectorAll("td").Select(td => Temiz(td.TextContent)).ToList();
            if (h.Count < 5 || Esit(h[0], "Toplam")) continue;
            degerlendirme.Add(new BolognaDegerlendirme(h[0], Sayi(h[1]), Sayi(h[2]), Sayi(h[3]), Sayi(h[4])));
        }

        var koordinator = BolumTablosu(belge, "Ders Öğretim Üyeleri")?
            .QuerySelectorAll("tbody tr")
            .Select(tr => tr.QuerySelectorAll("td").Select(td => Temiz(td.TextContent)).ToList())
            .FirstOrDefault(h => h.Count >= 2 && Esit(h[0], "Koordinatör"))?[1];

        return new BolognaDers(kod, ad, akts, SonrakiHucre(belge, "Dersin Dili"), koordinator, SonrakiHucre(belge, "Dersin Amacı"),
            ciktilar, degerlendirme);
    }

    // ---------- Eski site (bologna.selcuk.edu.tr): yeni site açılmadığında yedek ----------

    /// <summary>
    /// Eski sitenin ders planı: her yarıyıl ayrı tablo ("Dönem 1" … "Dönem 8"); satırlarda Kod · Ders Adı · AKTS · Tür ·
    /// Koordinatör. Ayrıntı anahtarı, ders adındaki bağlantının <c>sDgetir('38467')</c> çağrısındaki sayıdır. Dil yazmaz.
    /// </summary>
    public static List<BolognaPlanDersi> EskiDersPlaniniOku(string html)
    {
        var belge = Ayristirici.ParseDocument(html);
        var sonuc = new List<BolognaPlanDersi>();
        var gorulen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var tablo in belge.QuerySelectorAll("table"))
        {
            var donem = EskiDonemKalibi().Match(Temiz(tablo.QuerySelector("thead th")?.TextContent ?? ""));
            if (!donem.Success) continue;
            var no = int.Parse(donem.Groups[1].Value);
            foreach (var tr in tablo.QuerySelectorAll("tbody tr"))
            {
                var h = tr.Children.Where(c => c.LocalName == "td").ToList();
                if (h.Count < 5) continue;
                var kod = Temiz(h[0].TextContent);
                if (kod.Length == 0 || !gorulen.Add(kod)) continue;
                var anahtar = EskiAnahtarKalibi().Match(h[1].QuerySelector("a")?.GetAttribute("onclick") ?? "");
                sonuc.Add(new BolognaPlanDersi(
                    kod,
                    Temiz(h[1].TextContent) is { Length: > 0 } ad ? ad : kod,
                    (no + 1) / 2,
                    no % 2 == 0,
                    Temiz(h[3].TextContent).Contains("Zorunlu", StringComparison.OrdinalIgnoreCase),
                    int.TryParse(Temiz(h[2].TextContent), out var akts) ? akts : null,
                    Temiz(h[4].TextContent) is { Length: > 0 } k ? k : null,
                    null,
                    anahtar.Success ? anahtar.Groups[1].Value : null));
            }
        }
        return sonuc;
    }

    /// <summary>Eski sitenin ders ayrıntısı (/Home/IDersAyrinti): başlıklar tablo başlığında (th) büyük harfle yazar.</summary>
    public static BolognaDers EskiDersAyrintisiniOku(string html)
    {
        var belge = Ayristirici.ParseDocument(html);
        string? Yanindaki(string etiket)
        {
            var td = belge.QuerySelectorAll("td").FirstOrDefault(t => Esit(t.TextContent, etiket));
            return td?.NextElementSibling is { } s && Temiz(s.TextContent) is { Length: > 0 } x ? x : null;
        }
        IElement? Tablo(string baslik) => belge.QuerySelectorAll("table").FirstOrDefault(t => t.QuerySelectorAll("thead th").Any(th => Esit(th.TextContent, baslik)));
        List<List<string>> Satirlar(IElement? t) => t?.QuerySelectorAll("tbody tr")
            .Select(tr => tr.QuerySelectorAll("td").Select(td => Temiz(td.TextContent)).ToList()).ToList() ?? [];

        // Başlık tablosu: "Ders Adı" satırı; altında "Dönem | Dersin Kodu | … | Dersin AKTS" başlıkları ve tbody'de değerleri.
        var ad = Yanindaki("Ders Adı");
        string? kod = null;
        int? akts = null;
        var baslikSatiri = belge.QuerySelectorAll("tr").FirstOrDefault(tr => tr.Children.Any(c => Esit(c.TextContent, "Dersin Kodu")));
        if (baslikSatiri?.Closest("table")?.QuerySelector("tbody tr") is { } degerSatiri)
        {
            var basliklar = baslikSatiri.Children.Select(c => Temiz(c.TextContent)).ToList();
            var degerler = degerSatiri.Children.Select(c => Temiz(c.TextContent)).ToList();
            string? Deger(Func<string, bool> uygun) => basliklar.FindIndex(b => uygun(b)) is var i && i >= 0 && i < degerler.Count ? degerler[i] : null;
            kod = Deger(b => b.Equals("Dersin Kodu", StringComparison.OrdinalIgnoreCase));
            akts = int.TryParse(Deger(b => b.Contains("AKTS", StringComparison.OrdinalIgnoreCase)), out var a) ? a : null;
        }
        if (string.IsNullOrEmpty(ad) || string.IsNullOrEmpty(kod))
            throw new FormatException("Eski Bologna ders sayfasında ders adı veya kodu bulunamadı; sayfanın yapısı değişmiş olabilir.");

        var ciktilar = Satirlar(Tablo("Ders Öğrenim Çıktıları")).Where(h => h.Count >= 2 && h[1].Length > 0).Select(h => h[1]).ToList();
        var degerlendirme = Satirlar(Tablo("Ders Değerlendirme Sistemi")).Where(h => h.Count >= 5 && !Esit(h[0], "Toplam"))
            .Select(h => new BolognaDegerlendirme(h[0], Sayi(h[1]), Sayi(h[2]), Sayi(h[3]), Sayi(h[4]))).ToList();
        var koordinator = Satirlar(Tablo("Ders Öğretim Üyeleri")).FirstOrDefault(h => h.Count >= 2 && Esit(h[0], "Koordinatör"))?[1];
        return new BolognaDers(kod, ad, akts, Yanindaki("Dersin Dili"), koordinator, Yanindaki("Dersin Amacı"), ciktilar, degerlendirme);
    }

    [GeneratedRegex(@"^Dönem\s*(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex EskiDonemKalibi();

    [GeneratedRegex(@"sDgetir\(\s*'?(\d+)'?\s*\)")]
    private static partial Regex EskiAnahtarKalibi();

    /// <summary>Gri başlık kutusu (ör. "Ders Öğrenim Çıktıları") ile aynı kapta duran ilk tablo.</summary>
    private static IElement? BolumTablosu(IDocument belge, string baslik)
    {
        var kutu = belge.QuerySelectorAll("div").FirstOrDefault(d => d.Children.Length == 0 && Esit(d.TextContent, baslik));
        for (var e = kutu?.NextElementSibling; e != null; e = e.NextElementSibling)
            if (e.LocalName == "table") return e;
            else if (e.QuerySelector("table") is { } ic) return ic;
        return null;
    }

    /// <summary>Başlık hücresinin (th) yanındaki ilk değer hücresi (td).</summary>
    private static string? SonrakiHucre(IDocument belge, string baslik)
    {
        var th = belge.QuerySelectorAll("th").FirstOrDefault(t => Esit(t.TextContent, baslik));
        for (var e = th?.NextElementSibling; e != null; e = e.NextElementSibling)
            if (e.LocalName == "td") return Temiz(e.TextContent) is { Length: > 0 } s ? s : null;
        return null;
    }

    /// <summary>Büyük/küçük harf farkını Türkçe kurallarıyla yok sayar (sayfada başlıklar bazen büyük harfle yazılı).</summary>
    private static bool Esit(string metin, string aranan) =>
        string.Equals(Temiz(metin).ToUpper(Tr), aranan.ToUpper(Tr), StringComparison.Ordinal);

    private static readonly System.Globalization.CultureInfo Tr = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");

    private static int Sayi(string s) => int.TryParse(s, out var n) ? n : 0;

    private static string Temiz(string s) => Bosluk().Replace(s, " ").Trim();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Bosluk();

    [GeneratedRegex(@"^(\d)\.\s*Sınıf", RegexOptions.IgnoreCase)]
    private static partial Regex SinifKalibi();
}
