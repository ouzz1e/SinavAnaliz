using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain;
using SinavAnaliz.Services.Yonetim;
using SinavAnaliz.Web.Altyapi;
using SinavAnaliz.Web.Areas.Yonetim.Models;

namespace SinavAnaliz.Web.Areas.Yonetim.Controllers;

/// <summary>Dekanlığın belirlediği harf notu ve genel değerlendirme kuralları.</summary>
[Authorize(Roles = Roller.Dekan)]
public class AyarlarController(AppDbContext db, NotKurallariServisi servis) : YonetimController
{
    public async Task<IActionResult> Index()
    {
        var a = await servis.AyarAsync();
        return View(new NotKurallariVM
        {
            VizeYuzdesi = a.VizeYuzdesi,
            FinalYuzdesi = a.FinalYuzdesi,
            CiktiBasariEsigi = a.CiktiBasariEsigi,
            EnFazlaBonus = a.EnFazlaBonus,
            GuncellemeTarihi = a.GuncellemeTarihi,
            Araliklar = await db.HarfNotuAraliklari.AsNoTracking().OrderByDescending(h => h.AltSinir)
                .Select(h => new HarfAraligiGirdisi(h.Id, h.Harf, h.AltSinir, h.Katsayi)).ToListAsync()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(NotKurallariVM m)
    {
        Bildir(await servis.KaydetAsync(m.VizeYuzdesi, m.FinalYuzdesi, m.CiktiBasariEsigi, m.EnFazlaBonus, m.Araliklar, User.Id()));
        return RedirectToAction(nameof(Index));
    }
}
