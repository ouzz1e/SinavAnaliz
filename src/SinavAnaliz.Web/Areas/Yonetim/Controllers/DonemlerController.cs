using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services.Yonetim;
using SinavAnaliz.Web.Altyapi;
using SinavAnaliz.Web.Areas.Yonetim.Models;

namespace SinavAnaliz.Web.Areas.Yonetim.Controllers;

/// <summary>Akademik dönemlerin açılması, aktif yapılması, kapatılıp arşivlenmesi: dekanlık.</summary>
[Authorize(Roles = Roller.Dekan)]
public class DonemlerController(AppDbContext db, KurumServisi servis) : YonetimController
{
    public async Task<IActionResult> Index()
    {
        var donemler = await db.Donemler.AsNoTracking()
            .OrderByDescending(d => d.AkademikYil).ThenByDescending(d => d.Yariyil)
            .ToListAsync();

        var acilisSayilari = await db.DersAcilislari.GroupBy(a => a.DonemId)
            .Select(g => new { g.Key, Sayi = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Sayi);
        var sinavSayilari = await db.Sinavlar.GroupBy(s => s.DersAcilis.DonemId)
            .Select(g => new { g.Key, Sayi = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Sayi);

        var (yil, yariyil) = SonrakiDonem(donemler.FirstOrDefault());
        return View(new DonemlerVM
        {
            Donemler = donemler.Select(d => new DonemSatiriVM
            {
                Id = d.Id,
                Ad = d.Ad,
                Aktif = d.Aktif,
                Kapali = d.KapanisTarihi != null,
                AcilisSayisi = acilisSayilari.GetValueOrDefault(d.Id),
                SinavSayisi = sinavSayilari.GetValueOrDefault(d.Id)
            }).ToList(),
            OnerilenAkademikYil = yil,
            OnerilenYariyil = yariyil
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(string akademikYil, Yariyil yariyil, bool aktifYap)
    {
        Bildir(await servis.DonemEkleAsync(akademikYil ?? "", yariyil, aktifYap, User.Id()));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AktifYap(int id)
    {
        Bildir(await servis.DonemAktifYapAsync(id, User.Id()));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kapat(int id, bool kapat = true)
    {
        Bildir(await servis.DonemKapatAsync(id, kapat, User.Id()));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        Bildir(await servis.DonemSilAsync(id, User.Id()));
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Formu bir sonraki dönemle önceden doldurmak için: Güz → Bahar, Bahar → sonraki yılın Güz'ü.</summary>
    private static (string Yil, Yariyil Yariyil) SonrakiDonem(Domain.Entities.Donem? son)
    {
        if (son == null)
        {
            var y = DateTime.Today.Month >= 8 ? DateTime.Today.Year : DateTime.Today.Year - 1;
            return ($"{y}-{y + 1}", Yariyil.Guz);
        }
        if (son.Yariyil == Yariyil.Guz) return (son.AkademikYil, Yariyil.Bahar);

        var bas = int.Parse(son.AkademikYil[..4]) + 1;
        return ($"{bas}-{bas + 1}", Yariyil.Guz);
    }
}
