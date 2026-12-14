using System.Text.RegularExpressions;

namespace SinavAnaliz.Services.Bologna;

/// <summary>
/// Selçuk Bologna sisteminden ders bilgisi çeker. Bir ders için iki istek yapılır: bölümün ders planı sayfası
/// (ders kodundan ayrıntı anahtarını bulmak için) ve dersin ayrıntısı. Ders planı aynı servis örneğinde bir kez
/// indirilir; toplu aktarımda bölüm başına tek istek yeter.
/// Yeni site (bolognayeni) açılmazsa (bağlantı/sertifika hatası, zaman aşımı ya da sunucu hatası) aynı bilgi eski siteden
/// (bologna.selcuk.edu.tr) okunur; eski sitedeki program adresi bölümün yeni adresinden türetilir.
/// </summary>
public partial class BolognaServisi(HttpClient http)
{
    public const string SiteAdresi = "https://bolognayeni.selcuk.edu.tr/";
    public const string EskiSiteAdresi = "https://bologna.selcuk.edu.tr/";

    private readonly Dictionary<string, Dictionary<string, string>> dersPlanlari = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Yeni site bu istekte bir kez açılmadıysa sonraki istekler doğrudan eski siteye gider.</summary>
    private bool yeniSiteKapali;

    /// <summary>Son okumanın hangi siteden yapıldığı (ekranda bilgi olarak gösterilebilir).</summary>
    public bool EskiSitedenOkundu => yeniSiteKapali;

    /// <summary>
    /// Eski sitenin kaydedilmiş sayfa kopyalarının klasörü (uygulamayla birlikte yayımlanır). Üniversitenin Bologna
    /// sunucusu yurt dışı/bulut barındırma adreslerinden gelen bağlantıları reddedebildiği için canlı sunucu siteye
    /// ulaşamazsa bu kopyadan okur. Dosya adı: eski sitedeki tam adresin SHA-256 özetinin ilk 32 hanesi; içerik
    /// gzip ile sıkıştırılmıştır (".html.gz"). Kopya Türkiye'deki bir bilgisayarda tools/bologna_kopya_kaydet.py ile yenilenir.
    /// </summary>
    public static string? KopyaKlasoru { get; set; }

    /// <summary>Bilgiler kaydedilmiş kopyadan okunduysa kopyanın tarihi (ekranda belirtilir).</summary>
    public DateTime? KopyaTarihi { get; private set; }

    private bool eskiSiteKapali;

    public static string KopyaDosyaAdi(string adres) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(adres)))[..32].ToLowerInvariant() + ".html.gz";

    private static string? KopyaYolu(string adres) =>
        KopyaKlasoru is { } k && File.Exists(Path.Combine(k, KopyaDosyaAdi(adres))) ? Path.Combine(k, KopyaDosyaAdi(adres)) : null;

    /// <summary>Eski siteden sayfa; site açılmıyorsa kaydedilmiş kopyası (varsa).</summary>
    private async Task<string> EskiSitedenAsync(string adres, CancellationToken iptal)
    {
        if (!eskiSiteKapali)
        {
            try { return await http.GetStringAsync(adres, iptal); }
            catch (HttpRequestException) when (KopyaYolu(adres) != null) { eskiSiteKapali = true; }
            catch (TaskCanceledException) when (!iptal.IsCancellationRequested && KopyaYolu(adres) != null) { eskiSiteKapali = true; }
        }
        var yol = KopyaYolu(adres) ?? throw new HttpRequestException("Bologna sitesine ve kayıtlı kopyasına ulaşılamadı.");
        KopyaTarihi = File.GetLastWriteTime(yol);
        await using var dosya = File.OpenRead(yol);
        await using var acik = new System.IO.Compression.GZipStream(dosya, System.IO.Compression.CompressionMode.Decompress);
        return await new StreamReader(acik, System.Text.Encoding.UTF8).ReadToEndAsync(iptal);
    }

    /// <summary>Bölümün Bologna adresi: "teknoloji_fakultesi-bilgisayar_muhendisligi" gibi; tam adres de verilebilir.</summary>
    public static string? ProgramAdresiniCoz(string? metin)
    {
        if (string.IsNullOrWhiteSpace(metin)) return null;
        var m = ProgramAdresiKalibi().Match(metin.Trim());
        return m.Success ? m.Groups["adres"].Value.ToLowerInvariant() : null;
    }

    /// <summary>"teknoloji_fakultesi-bilgisayar_muhendisligi" → eski sitedeki "teknoloji-bilgisayar_muhendisligi-bilgisayar_muhendisligi-lisans".</summary>
    public static string EskiProgramAdresi(string programAdresi)
    {
        var p = programAdresi.Split('-', 2);
        if (p.Length < 2) return programAdresi;
        var fakulte = p[0].EndsWith("_fakultesi") ? p[0][..^"_fakultesi".Length] : p[0];
        return $"{fakulte}-{p[1]}-{p[1]}-lisans";
    }

    /// <summary>Yeni siteden sayfa ister; site açılmıyorsa null döner (ve bu servis örneğinde bir daha denemez).</summary>
    private async Task<string?> YeniSitedenAsync(string yol, CancellationToken iptal)
    {
        if (yeniSiteKapali) return null;
        try { return await http.GetStringAsync(yol, iptal); }
        catch (HttpRequestException e) when (e.StatusCode is null || (int)e.StatusCode >= 500) { yeniSiteKapali = true; return null; }
        catch (TaskCanceledException) when (!iptal.IsCancellationRequested) { yeniSiteKapali = true; return null; }
    }

    /// <summary>Ders kodu → ayrıntı anahtarı; hangi siteden okunduysa o sitenin anahtarı.</summary>
    private async Task<Dictionary<string, string>?> PlanAnahtarlariAsync(string programAdresi, CancellationToken iptal)
    {
        var onbellek = (yeniSiteKapali ? "eski:" : "") + programAdresi;
        if (dersPlanlari.TryGetValue(onbellek, out var plan)) return plan;
        var sayfa = await YeniSitedenAsync($"{programAdresi}/dersler", iptal);
        plan = sayfa != null
            ? BolognaOkuyucu.DersListesiniOku(sayfa)
            : BolognaOkuyucu.EskiDersPlaniniOku(await EskiSitedenAsync($"{EskiSiteAdresi}tr/dersler/{EskiProgramAdresi(programAdresi)}", iptal))
                .Where(d => d.Anahtar != null).ToDictionary(d => d.Kod, d => d.Anahtar!, StringComparer.OrdinalIgnoreCase);
        if (plan.Count == 0) return null;
        dersPlanlari[(yeniSiteKapali ? "eski:" : "") + programAdresi] = plan;
        return plan;
    }

    /// <summary>Bölümün Bologna ders planındaki bütün dersler (kod, ad, sınıf, yarıyıl, tür, AKTS, koordinatör, dil).</summary>
    public async Task<(List<BolognaPlanDersi>? Dersler, string? Hata)> DersPlaniGetirAsync(string programAdresi, CancellationToken iptal = default)
    {
        try
        {
            var sayfa = await YeniSitedenAsync($"{programAdresi}/dersler", iptal);
            var dersler = sayfa != null
                ? BolognaOkuyucu.DersPlaniniOku(sayfa)
                : BolognaOkuyucu.EskiDersPlaniniOku(await EskiSitedenAsync($"{EskiSiteAdresi}tr/dersler/{EskiProgramAdresi(programAdresi)}", iptal));
            if (dersler.Count == 0)
                return (null, $"Bologna'da \"{programAdresi}\" programının ders planı bulunamadı. Bölümün Bologna adresini kontrol edin.");
            dersPlanlari[(yeniSiteKapali ? "eski:" : "") + programAdresi] = dersler.Where(d => d.Anahtar != null)
                .ToDictionary(d => d.Kod, d => d.Anahtar!, StringComparer.OrdinalIgnoreCase);
            return (dersler, null);
        }
        catch (Exception e) when (Hata(e, iptal) is { } mesaj)
        {
            return (null, mesaj);
        }
    }

    public async Task<(BolognaDers? Ders, string? Hata)> DersGetirAsync(string programAdresi, string dersKodu, CancellationToken iptal = default)
    {
        try
        {
            var eskiden = yeniSiteKapali;
            var plan = await PlanAnahtarlariAsync(programAdresi, iptal);
            if (plan == null)
                return (null, $"Bologna'da \"{programAdresi}\" programının ders planı bulunamadı. Bölümün Bologna adresini kontrol edin.");
            if (!plan.TryGetValue(dersKodu.Trim(), out var anahtar))
                return (null, $"{dersKodu} kodlu ders bölümün Bologna ders planında yok.");

            if (yeniSiteKapali)
            {
                var eski = await EskiSitedenAsync(
                    $"{EskiSiteAdresi}Home/IDersAyrinti?id={Uri.EscapeDataString(anahtar)}&lang=tr&programId={EskiProgramAdresi(programAdresi)}", iptal);
                return (BolognaOkuyucu.EskiDersAyrintisiniOku(eski), null);
            }
            var ayrinti = await YeniSitedenAsync($"ajax/ajax_course_details.php?hash={Uri.EscapeDataString(anahtar)}", iptal);
            if (ayrinti != null) return (BolognaOkuyucu.DersAyrintisiniOku(ayrinti), null);
            // Yeni site plan ile ayrıntı arasında kapandı: anahtarlar eski sitede farklı olduğundan baştan eski siteden okunur.
            return eskiden ? (null, "Bologna sitesine ulaşılamadı.") : await DersGetirAsync(programAdresi, dersKodu, iptal);
        }
        catch (Exception e) when (Hata(e, iptal) is { } mesaj)
        {
            return (null, mesaj);
        }
    }

    /// <summary>Kullanıcıya gösterilecek hata; beklenmeyen hatalarda null (yukarı fırlatılır).</summary>
    private static string? Hata(Exception e, CancellationToken iptal) => e switch
    {
        HttpRequestException h => $"Bologna sitelerine (yeni ve eski) ulaşılamadı ({(h.StatusCode is { } k ? (int)k : "bağlantı hatası")}). Daha sonra tekrar deneyin.",
        TaskCanceledException when !iptal.IsCancellationRequested => "Bologna sitesi zamanında yanıt vermedi. Daha sonra tekrar deneyin.",
        FormatException f => f.Message,
        _ => null
    };

    // Kısa ad ya da "https://bolognayeni.selcuk.edu.tr/teknoloji_fakultesi-bilgisayar_muhendisligi/dersler" gibi tam adres
    [GeneratedRegex(@"^(?:https?://[^/]+/)?(?<adres>[a-z0-9_]+-[a-z0-9_]+)(?:/.*)?$", RegexOptions.IgnoreCase)]
    private static partial Regex ProgramAdresiKalibi();
}
