using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Services;
using SinavAnaliz.Services.Hesap;
using SinavAnaliz.Web.ViewModels;

namespace SinavAnaliz.Web.Controllers;

/// <summary>Giriş, çıkış, şifre değiştirme ve şifremi unuttum akışı.</summary>
public class HesapController(
    SignInManager<Kullanici> oturum,
    UserManager<Kullanici> kullanicilar,
    SifreSifirlamaServisi sifreSifirlama,
    IslemKaydiServisi islemKaydi,
    SinavAnaliz.Data.AppDbContext db) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Giris(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Pano");
        return View(new GirisVM { DonusAdresi = returnUrl });
    }

    [AllowAnonymous]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("giris")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisVM model)
    {
        if (!ModelState.IsValid) return View(model);

        var kullanici = await kullanicilar.FindByEmailAsync(model.Eposta.Trim());
        if (kullanici is { Aktif: true })
        {
            var sonuc = await oturum.PasswordSignInAsync(kullanici, model.Sifre, model.BeniHatirla, lockoutOnFailure: true);
            if (sonuc.Succeeded)
            {
                if (kullanici.SifreDegistirmeli && kullanici.GeciciSifreSonTarihi < DateTime.Now)
                {
                    await oturum.SignOutAsync();
                    await GirisKaydiAsync(kullanici.Id, "Giriş reddedildi", "Geçici şifrenin süresi dolmuş");
                    ModelState.AddModelError("", "Geçici şifrenizin süresi dolmuş. Hesabınızı açan yöneticiden yeni bir geçici şifre isteyin "
                        + "ya da \"Şifremi unuttum\" ile talep oluşturun.");
                    return View(model);
                }
                await GirisKaydiAsync(kullanici.Id, "Giriş yapıldı", null);
                if (kullanici.SifreDegistirmeli) return RedirectToAction(nameof(SifreDegistir));
                return Url.IsLocalUrl(model.DonusAdresi) ? Redirect(model.DonusAdresi) : RedirectToAction("Index", "Pano");
            }
            if (sonuc.IsLockedOut)
            {
                await GirisKaydiAsync(kullanici.Id, "Hesap kilitlendi", "Art arda hatalı şifre denemesi");
                ModelState.AddModelError("", "Çok sayıda hatalı deneme. Hesabınız 10 dakika kilitlendi.");
                return View(model);
            }
        }

        // Hatalı deneme kaydı: kayıtlı hesaba aitse o kullanıcıya, değilse kullanıcısız (yalnızca bilgi işlem görür).
        await GirisKaydiAsync(kullanici?.Id, "Hatalı giriş denemesi",
            kullanici == null ? $"Kayıtlı olmayan e-posta: {model.Eposta.Trim()[..Math.Min(model.Eposta.Trim().Length, 100)]}"
                              : kullanici.Aktif ? "Şifre hatalı" : "Pasif hesap");
        ModelState.AddModelError("", "E-posta veya şifre hatalı.");
        return View(model);
    }

    private async Task GirisKaydiAsync(int? kullaniciId, string islem, string? detay)
    {
        islemKaydi.Ekle(kullaniciId, islem, $"{detay}{(detay != null ? " · " : "")}IP {HttpContext.Connection.RemoteIpAddress}");
        await db.SaveChangesAsync();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await oturum.SignOutAsync();
        return RedirectToAction(nameof(Giris));
    }

    [HttpGet]
    public async Task<IActionResult> SifreDegistir()
    {
        var kullanici = await kullanicilar.GetUserAsync(User);
        return View(new SifreDegistirVM { Zorunlu = kullanici?.SifreDegistirmeli == true });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SifreDegistir(SifreDegistirVM model)
    {
        var kullanici = await kullanicilar.GetUserAsync(User);
        if (kullanici == null) return RedirectToAction(nameof(Giris));
        model.Zorunlu = kullanici.SifreDegistirmeli;
        if (!ModelState.IsValid) return View(model);

        if (model.MevcutSifre == model.YeniSifre)
        {
            ModelState.AddModelError(nameof(model.YeniSifre), "Yeni şifre mevcut şifreyle aynı olamaz.");
            return View(model);
        }

        var sonuc = await kullanicilar.ChangePasswordAsync(kullanici, model.MevcutSifre, model.YeniSifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors) ModelState.AddModelError("", hata.Description);
            return View(model);
        }

        kullanici.SifreDegistirmeli = false;
        kullanici.GeciciSifreSonTarihi = null;
        await kullanicilar.UpdateAsync(kullanici);
        islemKaydi.Ekle(kullanici.Id, "Şifre değiştirildi");
        await oturum.RefreshSignInAsync(kullanici); // "şifre değiştirmeli" bilgisi çerezden silinsin
        TempData["Basari"] = "Şifreniz değiştirildi.";
        return RedirectToAction("Index", "Pano");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult SifremiUnuttum() => View(new SifremiUnuttumVM());

    [AllowAnonymous]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("giris")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SifremiUnuttum(SifremiUnuttumVM model)
    {
        if (!ModelState.IsValid) return View(model);
        var kod = await sifreSifirlama.TalepOlusturAsync(model.Eposta);
        return View("TalepAlindi", new TalepAlindiVM { Eposta = model.Eposta.Trim(), TalepKodu = kod });
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult SifreBelirle(string? eposta) => View(new SifreBelirleVM { Eposta = eposta ?? "" });

    [AllowAnonymous]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("giris")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SifreBelirle(SifreBelirleVM model)
    {
        if (!ModelState.IsValid) return View(model);

        var sonuc = await sifreSifirlama.YeniSifreBelirleAsync(model.Eposta, model.TalepKodu, model.YeniSifre);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError("", sonuc.Mesaj);
            return View(model);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Giris));
    }

    [AllowAnonymous]
    public IActionResult ErisimEngellendi() => View();
}
