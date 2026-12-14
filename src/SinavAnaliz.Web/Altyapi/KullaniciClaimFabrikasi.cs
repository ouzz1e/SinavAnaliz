using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SinavAnaliz.Domain.Entities;

namespace SinavAnaliz.Web.Altyapi;

public static class OzelClaimler
{
    public const string GorunenAd = "sa:gorunen_ad";
    public const string SifreDegistirmeli = "sa:sifre_degistirmeli";
    public const string BasHarfler = "sa:bas_harfler";
}

/// <summary>Oturum çerezine ad-soyad ve "şifre değiştirmeli" bilgisini ekler (her istekte veritabanına gitmemek için).</summary>
public class KullaniciClaimFabrikasi(
    UserManager<Kullanici> userManager,
    RoleManager<IdentityRole<int>> roleManager,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<Kullanici, IdentityRole<int>>(userManager, roleManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(Kullanici kullanici)
    {
        var kimlik = await base.GenerateClaimsAsync(kullanici);
        kimlik.AddClaim(new Claim(OzelClaimler.GorunenAd, kullanici.GorunenAd));
        kimlik.AddClaim(new Claim(OzelClaimler.BasHarfler, BasHarfler(kullanici.AdSoyad)));
        if (kullanici.SifreDegistirmeli)
            kimlik.AddClaim(new Claim(OzelClaimler.SifreDegistirmeli, "1"));
        return kimlik;
    }

    /// <summary>"Ayşe Nur Yılmaz" → "AY"</summary>
    private static string BasHarfler(string adSoyad)
    {
        var parcalar = adSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parcalar.Length == 0) return "?";
        var ilk = parcalar[0][..1];
        return parcalar.Length == 1 ? ilk : ilk + parcalar[^1][..1];
    }
}

public static class ClaimsPrincipalUzantilari
{
    public static string GorunenAd(this ClaimsPrincipal k) =>
        k.FindFirstValue(OzelClaimler.GorunenAd) ?? k.Identity?.Name ?? "";

    public static string BasHarfler(this ClaimsPrincipal k) =>
        k.FindFirstValue(OzelClaimler.BasHarfler) ?? "?";

    public static int Id(this ClaimsPrincipal k) =>
        int.Parse(k.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
