using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain;
using SinavAnaliz.Services.Yetki;
using SinavAnaliz.Services.Yonetim;
using SinavAnaliz.Web.Altyapi;
using SinavAnaliz.Web.Areas.Yonetim.Models;

namespace SinavAnaliz.Web.Areas.Yonetim.Controllers;

/// <summary>Kullanıcı hesapları: her yönetici yalnızca kendi kapsamındaki ve kendisinden alt roldeki kullanıcıları görür ve yönetir.</summary>
public class KullanicilarController(AppDbContext db, KullaniciYonetimServisi servis, YetkiServisi yetki) : YonetimController
{
    public async Task<IActionResult> Index(string? arama, string? rol, int? bolumId)
    {
        var kapsam = await KapsamAsync();
        var sorgu = yetki.YonetebildigiKullanicilar(kapsam).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(arama))
            sorgu = sorgu.Where(u => u.AdSoyad.Contains(arama) || u.Email!.Contains(arama));
        if (bolumId != null)
            sorgu = sorgu.Where(u => u.BolumId == bolumId);
        if (!string.IsNullOrWhiteSpace(rol))
            sorgu = sorgu.Where(u => db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == rol)));

        var kullanicilar = await sorgu
            .OrderByDescending(u => u.Aktif).ThenBy(u => u.AdSoyad)
            .Select(u => new KullaniciSatiriVM
            {
                Id = u.Id,
                AdSoyad = u.AdSoyad,
                Unvan = u.Unvan,
                Eposta = u.Email!,
                Bolum = u.Bolum != null ? u.Bolum.Ad : null,
                Roller = db.UserRoles.Where(ur => ur.UserId == u.Id)
                    .Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name!).ToList(),
                Aktif = u.Aktif,
                SifreDegistirmeli = u.SifreDegistirmeli
            })
            .ToListAsync();

        return View(new KullaniciListesiVM
        {
            Kullanicilar = kullanicilar,
            Arama = arama,
            Rol = rol,
            BolumId = bolumId,
            Bolumler = await BolumSecenekleriAsync(),
            AtanabilirRoller = kapsam.AtanabilirRoller
        });
    }

    [HttpGet]
    public async Task<IActionResult> Yeni() =>
        View("Form", new KullaniciFormVM { Bolumler = await BolumSecenekleriAsync(), AtanabilirRoller = (await KapsamAsync()).AtanabilirRoller });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Yeni(KullaniciFormVM model)
    {
        if (!ModelState.IsValid) return await FormuTekrarGosterAsync(model);

        var (sonuc, geciciSifre) = await servis.OlusturAsync(FormdanServise(model), await KapsamAsync());
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError("", sonuc.Mesaj);
            return await FormuTekrarGosterAsync(model);
        }

        var id = await db.Users.Where(u => u.Email == model.Eposta.Trim()).Select(u => u.Id).FirstAsync();
        return View("GeciciSifre", new GeciciSifreVM
        {
            KullaniciId = id,
            AdSoyad = model.AdSoyad,
            Eposta = model.Eposta.Trim(),
            GeciciSifre = geciciSifre!,
            YeniKullanici = true
        });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var k = await yetki.YonetebildigiKullanicilar(await KapsamAsync()).AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        if (k == null) return NotFound();

        var roller = await db.UserRoles.Where(ur => ur.UserId == id)
            .Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name!).ToListAsync();

        return View("Form", new KullaniciFormVM
        {
            Id = k.Id,
            AdSoyad = k.AdSoyad,
            Unvan = k.Unvan,
            Eposta = k.Email!,
            BolumId = k.BolumId,
            Roller = roller,
            Aktif = k.Aktif,
            Bolumler = await BolumSecenekleriAsync(),
            AtanabilirRoller = (await KapsamAsync()).AtanabilirRoller
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(KullaniciFormVM model)
    {
        if (!ModelState.IsValid) return await FormuTekrarGosterAsync(model);

        var sonuc = await servis.GuncelleAsync(FormdanServise(model), await KapsamAsync());
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError("", sonuc.Mesaj);
            return await FormuTekrarGosterAsync(model);
        }

        Bildir(sonuc);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GeciciSifre(int id)
    {
        var (sonuc, geciciSifre) = await servis.GeciciSifreVerAsync(id, await KapsamAsync());
        if (!sonuc.Basarili)
        {
            Bildir(sonuc);
            return RedirectToAction(nameof(Duzenle), new { id });
        }

        var k = await db.Users.AsNoTracking().FirstAsync(u => u.Id == id);
        return View("GeciciSifre", new GeciciSifreVM
        {
            KullaniciId = id,
            AdSoyad = k.AdSoyad,
            Eposta = k.Email!,
            GeciciSifre = geciciSifre!
        });
    }

    // ---------- Bologna'dan toplu hesap ----------

    /// <summary>Bölümün Bologna ders planındaki koordinatörlerden hesabı olmayanları listeler; hiçbir şey kaydetmez.</summary>
    [HttpGet]
    public async Task<IActionResult> Bologna(int? bolumId, [FromServices] SinavAnaliz.Services.Bologna.BolognaHesapServisi bologna)
    {
        var kapsam = await KapsamAsync();
        if (!kapsam.AtanabilirRoller.Contains(Roller.OgretimElemani)) return Forbid();
        var model = new BolognaHesapVM { BolumSecilebilir = kapsam.Dekan || kapsam.BilgiIslem };
        model.Bolumler = await BolumSecenekleriAsync();
        model.BolumId = model.BolumSecilebilir ? bolumId : kapsam.BolumId;
        if (model.BolumId is int id)
        {
            if (!model.Bolumler.Any(b => b.Value == id.ToString())) return Forbid();
            (model.Adaylar, model.Hata) = await bologna.OnizleAsync(id);
        }
        return View(model);
    }

    /// <summary>Seçilen adaylara öğretim elemanı hesabı açar; geçici şifreler bir kez, sonuç ekranında gösterilir.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> BolognaOlustur(int bolumId, List<BolognaHesapGirdisi> adaylar)
    {
        var kapsam = await KapsamAsync();
        if (!kapsam.AtanabilirRoller.Contains(Roller.OgretimElemani)) return Forbid();
        if (!(await BolumSecenekleriAsync()).Any(b => b.Value == bolumId.ToString())) return Forbid();

        var sonuclar = new List<TopluHesapSatiri>();
        foreach (var a in adaylar.Where(a => a.Sec))
        {
            var (sonuc, sifre) = await servis.OlusturAsync(new KullaniciFormu
            {
                AdSoyad = a.AdSoyad, Unvan = a.Unvan, Eposta = a.Eposta?.Trim() ?? "", BolumId = bolumId, Roller = [Roller.OgretimElemani]
            }, kapsam);
            sonuclar.Add(new TopluHesapSatiri(a.AdSoyad, a.Eposta?.Trim() ?? "", sonuc.Basarili ? sifre : null, sonuc.Basarili ? null : sonuc.Mesaj));
        }
        if (sonuclar.Count == 0)
        {
            TempData["Hata"] = "Hesap açılacak kimse seçilmedi.";
            return RedirectToAction(nameof(Bologna), new { bolumId });
        }
        return View("BolognaSonuc", sonuclar);
    }

    private async Task<IActionResult> FormuTekrarGosterAsync(KullaniciFormVM model)
    {
        model.Bolumler = await BolumSecenekleriAsync();
        model.AtanabilirRoller = (await KapsamAsync()).AtanabilirRoller;
        return View("Form", model);
    }

    private static KullaniciFormu FormdanServise(KullaniciFormVM m) => new()
    {
        Id = m.Id,
        AdSoyad = m.AdSoyad,
        Unvan = m.Unvan,
        Eposta = m.Eposta,
        BolumId = m.BolumId,
        Roller = m.Roller,
        Aktif = m.Id == null || m.Aktif
    };

    private async Task<List<SelectListItem>> BolumSecenekleriAsync() =>
        await yetki.YonetebildigiBolumler(await KapsamAsync()).AsNoTracking()
            .OrderBy(b => b.Fakulte.Ad).ThenBy(b => b.Ad)
            .Select(b => new SelectListItem($"{b.Ad} — {b.Fakulte.Ad}", b.Id.ToString()))
            .ToListAsync();
}
