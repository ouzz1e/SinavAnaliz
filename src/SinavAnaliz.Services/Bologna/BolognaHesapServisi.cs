using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;

namespace SinavAnaliz.Services.Bologna;

/// <summary>Bologna ders planındaki bir koordinatör: hesap açılacak aday ya da sistemde zaten hesabı olan kişi.</summary>
/// <param name="OnerilenEposta">Addan üretilen öneri (ad.soyad@selcuk.edu.tr); hesap açılmadan önce düzeltilebilir.</param>
/// <param name="Dersler">Koordinatör olduğu derslerin kodları.</param>
/// <param name="MevcutEposta">Hesabı varsa (aynı e-posta ya da aynı ad) o hesabın e-postası.</param>
public record BolognaHesapAdayi(string? Unvan, string AdSoyad, string OnerilenEposta, List<string> Dersler, string? MevcutEposta, string? MevcutNedeni);

/// <summary>
/// Bölümün öğretim elemanı hesaplarını Bologna'dan toplu açmak için aday listesi. Bologna ders planı her dersin
/// koordinatörünün unvanlı adını verir (e-posta vermez); e-posta addan önerilir. Önerilen e-postayla ya da aynı adla
/// hesabı olan kişiler "hesabı var" olarak ayrılır, yalnızca hesabı olmayanlar açılmaya aday olur. Hiçbir şey kaydetmez.
/// </summary>
public class BolognaHesapServisi(AppDbContext db, BolognaServisi bologna)
{
    public const string EpostaUzantisi = "@selcuk.edu.tr";

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly Dictionary<string, string> Unvanlar = new()
    {
        ["PROF."] = "Prof.", ["DOÇ."] = "Doç.", ["DR."] = "Dr.", ["ÖĞR."] = "Öğr.", ["ÜYESİ"] = "Üyesi", ["GÖR."] = "Gör.",
        ["ARŞ."] = "Arş.", ["ÖĞRETİM"] = "Öğretim", ["GÖREVLİSİ"] = "Görevlisi", ["ELEMANI"] = "Elemanı", ["UZM."] = "Uzm."
    };

    public async Task<(List<BolognaHesapAdayi>? Adaylar, string? Hata)> OnizleAsync(int bolumId, CancellationToken iptal = default)
    {
        var adres = await db.Bolumler.Where(b => b.Id == bolumId).Select(b => b.BolognaAdresi).FirstOrDefaultAsync(iptal);
        if (adres == null) return (null, "Bölümün Bologna adresi tanımlı değil. Dekanlık Yönetim → Fakülte ve bölümler ekranından ekleyebilir.");

        var (plan, hata) = await bologna.DersPlaniGetirAsync(adres, iptal);
        if (plan == null) return (null, hata);

        var kullanicilar = await db.Users.AsNoTracking().Select(u => new { u.AdSoyad, u.Email }).ToListAsync(iptal);
        var epostalar = kullanicilar.Where(u => u.Email != null).Select(u => u.Email!.ToLowerInvariant()).ToHashSet();
        var adlar = kullanicilar.GroupBy(u => BolognaDersAktarimServisi.AdAnahtari(u.AdSoyad))
            .ToDictionary(g => g.Key, g => g.First().Email);

        return (plan.Where(p => !string.IsNullOrWhiteSpace(p.Koordinator))
            .GroupBy(p => BolognaDersAktarimServisi.AdAnahtari(p.Koordinator!))
            .Select(g =>
            {
                var (unvan, ad) = Ayir(g.First().Koordinator!);
                var eposta = EpostaOner(ad);
                var (mevcut, neden) = epostalar.Contains(eposta) ? (eposta, "Bu e-postayla hesap var")
                    : adlar.TryGetValue(g.Key, out var e) ? (e, "Aynı adla hesap var") : ((string?)null, (string?)null);
                return new BolognaHesapAdayi(unvan, ad, eposta, g.Select(p => p.Kod).Distinct().OrderBy(k => k).ToList(), mevcut, neden);
            })
            .OrderBy(a => a.MevcutEposta != null).ThenBy(a => a.AdSoyad, StringComparer.Create(Tr, true))
            .ToList(), null);
    }

    /// <summary>"DR. ÖĞR. ÜYESİ SEMA SERVİ" → ("Dr. Öğr. Üyesi", "Sema Servi"). Eski site unvanları bitişik yazar: "DOÇ.DR. ADEM GÖLCÜK".</summary>
    public static (string? Unvan, string AdSoyad) Ayir(string koordinator)
    {
        var parcalar = koordinator.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .SelectMany(p => System.Text.RegularExpressions.Regex.Split(p, @"(?<=\.)(?=\S)")).ToArray();
        var unvan = parcalar.TakeWhile(p => Unvanlar.ContainsKey(p.ToUpper(Tr))).Select(p => Unvanlar[p.ToUpper(Tr)]).ToList();
        var ad = parcalar.Skip(unvan.Count).Select(p => p.Length > 1 ? char.ToUpper(p[0], Tr) + p[1..].ToLower(Tr) : p.ToUpper(Tr));
        return (unvan.Count > 0 ? string.Join(' ', unvan) : null, string.Join(' ', ad));
    }

    /// <summary>"Ayşe Nur Çelik" → "ayse.celik@selcuk.edu.tr" (ilk ad ve soyad, Türkçe harfler sadeleştirilir).</summary>
    public static string EpostaOner(string adSoyad)
    {
        var p = adSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Sadelestir).Where(x => x.Length > 0).ToList();
        if (p.Count == 0) return "";
        return (p.Count == 1 ? p[0] : $"{p[0]}.{p[^1]}") + EpostaUzantisi;
    }

    private static string Sadelestir(string kelime)
    {
        var sb = new StringBuilder();
        foreach (var c in kelime.ToLower(Tr))
            sb.Append(c switch { 'ç' => 'c', 'ğ' => 'g', 'ı' => 'i', 'ö' => 'o', 'ş' => 's', 'ü' => 'u', 'â' => 'a', 'î' => 'i', 'û' => 'u', _ => c });
        return new string(sb.ToString().Where(char.IsAsciiLetterOrDigit).ToArray());
    }
}
