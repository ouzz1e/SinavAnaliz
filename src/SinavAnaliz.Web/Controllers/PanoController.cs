using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services.Hesap;
using SinavAnaliz.Services.Yetki;
using SinavAnaliz.Web.Altyapi;
using SinavAnaliz.Web.ViewModels;

namespace SinavAnaliz.Web.Controllers;

/// <summary>Giriş sonrası ana sayfa: seçili dönemin ders kartları.</summary>
public class PanoController(
    YetkiServisi yetki,
    DonemBaglami donemBaglami,
    SifreSifirlamaServisi sifreSifirlama,
    AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        // Ders vermeyen sistem yöneticisinin işi yönetim panelindedir.
        if (User.IsInRole(Roller.SistemYoneticisi) && !User.IsInRole(Roller.OgretimElemani)
            && !User.IsInRole(Roller.BolumBaskani) && !User.IsInRole(Roller.Dekan))
            return RedirectToAction("Index", "Ana", new { area = "Yonetim" });

        var donem = await donemBaglami.SeciliDonemAsync();
        var kullaniciId = User.Id();
        var model = new PanoVM { Donem = donem };

        if (User.IsInRole(Roller.BolumBaskani) || User.IsInRole(Roller.Dekan) || User.IsInRole(Roller.SistemYoneticisi))
            model.BekleyenOnaySayisi = await sifreSifirlama.YetkiliOlduguTalepler(await yetki.YonetimKapsamiAsync(User))
                .CountAsync(t => t.Durum == OnayDurumu.Beklemede);

        if (User.IsInRole(Roller.Dekan))
            model.BekleyenOptikFormat = await db.OptikFormSablonlari.AnyAsync(s => s.OnayDurumu == OnayDurumu.Beklemede);

        if (donem == null) return View(model);

        var kartlar = await (await yetki.GorebildigiAcilislarAsync(User))
            .Where(a => a.DonemId == donem.Id)
            .OrderBy(a => a.Ders.Kod)
            .Select(a => new DersKartiVM
            {
                AcilisId = a.Id,
                Kod = a.Ders.Kod,
                Ad = a.Ders.Ad,
                BolumAd = a.Ders.Bolum.Ad,
                Egitmenler = a.Egitmenler.Select(e => e.Kullanici.AdSoyad).ToList(),
                OgrenciSayisi = a.Kayitlar.Count,
                GirilenSinavlar = a.Sinavlar.Select(s => s.Tur).ToList(),
                Yazabilir = a.Egitmenler.Any(e => e.KullaniciId == kullaniciId)
            })
            .ToListAsync();

        model.Derslerim = kartlar.Where(k => k.Yazabilir).ToList();
        model.GozetimDersleri = kartlar.Where(k => !k.Yazabilir).ToList();
        model.GozetimBasligi = User.IsInRole(Roller.Dekan) ? "Fakültedeki dersler" : "Bölümdeki diğer dersler";

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult DonemSec(int donemId, string? donusAdresi)
    {
        donemBaglami.Sec(donemId);
        return Url.IsLocalUrl(donusAdresi) ? Redirect(donusAdresi) : RedirectToAction(nameof(Index));
    }
}
