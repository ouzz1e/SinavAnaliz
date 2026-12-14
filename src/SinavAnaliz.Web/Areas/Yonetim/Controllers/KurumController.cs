using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain;
using SinavAnaliz.Services.Yonetim;
using SinavAnaliz.Web.Altyapi;
using SinavAnaliz.Web.Areas.Yonetim.Models;

namespace SinavAnaliz.Web.Areas.Yonetim.Controllers;

/// <summary>Fakülte ve bölüm tanımları: fakülteleri bilgi işlem, fakültenin bölümlerini dekan tanımlar.</summary>
[Authorize(Roles = Roller.SistemYoneticisi + "," + Roller.Dekan)]
public class KurumController(AppDbContext db, KurumServisi servis) : YonetimController
{
    public async Task<IActionResult> Index()
    {
        var k = await KapsamAsync();
        return View(new KurumVM
        {
            FakulteYonetebilir = k.BilgiIslem,
            Fakulteler = await db.Fakulteler.AsNoTracking()
                .Where(f => k.BilgiIslem || f.Id == k.FakulteId)
                .OrderBy(f => f.Ad)
                .Select(f => new FakulteSatiriVM
                {
                    Id = f.Id,
                    Ad = f.Ad,
                    Bolumler = f.Bolumler.OrderBy(b => b.Ad).Select(b => new BolumSatiriVM
                    {
                        Id = b.Id,
                        Ad = b.Ad,
                        BolognaAdresi = b.BolognaAdresi,
                        DersSayisi = b.Dersler.Count,
                        KullaniciSayisi = b.Kullanicilar.Count
                    }).ToList()
                })
                .ToListAsync()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> FakulteKaydet(int? id, string ad)
    {
        if (!(await KapsamAsync()).BilgiIslem) return Forbid();
        Bildir(await servis.FakulteKaydetAsync(id, ad ?? "", User.Id()));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> FakulteSil(int id)
    {
        if (!(await KapsamAsync()).BilgiIslem) return Forbid();
        Bildir(await servis.FakulteSilAsync(id, User.Id()));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> BolumKaydet(int? id, int fakulteId, string ad, string? bolognaAdresi)
    {
        if (!await FakulteYetkisiAsync(fakulteId) || (id != null && !await db.Bolumler.AnyAsync(b => b.Id == id && b.FakulteId == fakulteId)))
            return Forbid();
        Bildir(await servis.BolumKaydetAsync(id, fakulteId, ad ?? "", User.Id(), bolognaAdresi));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> BolumSil(int id)
    {
        var fakulteId = await db.Bolumler.Where(b => b.Id == id).Select(b => (int?)b.FakulteId).FirstOrDefaultAsync();
        if (fakulteId == null) return NotFound();
        if (!await FakulteYetkisiAsync(fakulteId.Value)) return Forbid();
        Bildir(await servis.BolumSilAsync(id, User.Id()));
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> FakulteYetkisiAsync(int fakulteId)
    {
        var k = await KapsamAsync();
        return k.BilgiIslem || (k.Dekan && k.FakulteId == fakulteId);
    }
}
