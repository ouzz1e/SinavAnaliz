using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Domain;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services.Hesap;
using SinavAnaliz.Services.Yetki;
using SinavAnaliz.Web.Altyapi;
using SinavAnaliz.Web.ViewModels;

namespace SinavAnaliz.Web.Controllers;

/// <summary>Onay bekleyen işler: şifre sıfırlama talepleri (bölüm başkanı). Optik format onayı (dekan) Hafta 3'te eklenecek.</summary>
[Authorize(Roles = Roller.BolumBaskani + "," + Roller.Dekan + "," + Roller.SistemYoneticisi)]
public class OnayController(SifreSifirlamaServisi sifreSifirlama, YetkiServisi yetki) : Controller
{
    public async Task<IActionResult> SifreTalepleri()
    {
        var talepler = await sifreSifirlama.YetkiliOlduguTalepler(await yetki.YonetimKapsamiAsync(User))
            .OrderByDescending(t => t.TalepTarihi)
            .Take(200)
            .Select(t => new SifreTalebiSatiriVM
            {
                Id = t.Id,
                AdSoyad = t.Kullanici.AdSoyad,
                Eposta = t.Kullanici.Email!,
                Bolum = t.Kullanici.Bolum != null ? t.Kullanici.Bolum.Ad : null,
                TalepTarihi = t.TalepTarihi,
                Durum = t.Durum,
                KararVeren = t.Onaylayan != null ? t.Onaylayan.AdSoyad : null,
                KararTarihi = t.KararTarihi,
                Kullanildi = t.KullanimTarihi != null
            })
            .ToListAsync();

        return View(new SifreTalepleriVM
        {
            Bekleyenler = talepler.Where(t => t.Durum == OnayDurumu.Beklemede).ToList(),
            Gecmis = talepler.Where(t => t.Durum != OnayDurumu.Beklemede).ToList()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SifreTalebiKarar(int id, bool onay)
    {
        var sonuc = await sifreSifirlama.KararVerAsync(id, onay, await yetki.YonetimKapsamiAsync(User));
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(SifreTalepleri));
    }

}
