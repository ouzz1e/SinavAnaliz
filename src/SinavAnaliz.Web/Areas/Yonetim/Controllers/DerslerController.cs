using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain;
using SinavAnaliz.Services.Bologna;
using SinavAnaliz.Services.Yonetim;
using SinavAnaliz.Web.Altyapi;
using SinavAnaliz.Web.Areas.Yonetim.Models;

namespace SinavAnaliz.Web.Areas.Yonetim.Controllers;

/// <summary>
/// Bölüm başkanlığının ders işleri: Bologna'dan ders aktarımı, ders kataloğu ve dönemlik açılışlarda öğretim elemanı
/// eşleştirmesi. Bölüm başkanı yalnızca kendi bölümünün derslerini görür ve değiştirir; her işlem sunucuda bölümle süzülür.
/// </summary>
[Authorize(Roles = Roller.BolumBaskani)]
public class DerslerController(AppDbContext db, DersServisi servis, DonemBaglami donemBaglami) : YonetimController
{
    private async Task<int> BolumIdAsync() => (await KapsamAsync()).BolumId ?? -1;

    private async Task<bool> DersBolumdeMiAsync(int dersId)
    {
        var bolumId = await BolumIdAsync();
        return await db.Dersler.AnyAsync(d => d.Id == dersId && d.BolumId == bolumId);
    }

    private async Task<bool> AcilisBolumdeMiAsync(int acilisId)
    {
        var bolumId = await BolumIdAsync();
        return await db.DersAcilislari.AnyAsync(a => a.Id == acilisId && a.Ders.BolumId == bolumId);
    }

    // ---------- Katalog ----------

    public async Task<IActionResult> Index(int? bolumId, string? arama)
    {
        bolumId = await BolumIdAsync();
        var sorgu = db.Dersler.AsNoTracking().Where(d => d.BolumId == bolumId);
        if (!string.IsNullOrWhiteSpace(arama)) sorgu = sorgu.Where(d => d.Kod.Contains(arama) || d.Ad.Contains(arama));

        return View(new DersKataloguVM
        {
            BolumId = bolumId,
            Arama = arama,
            Bolumler = await BolumSecenekleriAsync(),
            Dersler = await sorgu.OrderBy(d => d.Kod).Select(d => new DersSatiriVM
            {
                Id = d.Id,
                Kod = d.Kod,
                Ad = d.Ad,
                Bolum = d.Bolum.Ad,
                Sinif = d.Sinif,
                Yariyil = d.Yariyil,
                Zorunlu = d.Zorunlu,
                Akts = d.Akts,
                Bologna = d.BolognaGuncellemeTarihi != null,
                AcilisSayisi = d.Acilislar.Count
            }).ToListAsync()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Yeni() =>
        View("Form", new DersFormVM { BolumId = await BolumIdAsync(), Bolumler = await BolumSecenekleriAsync() });

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var bolumId = await BolumIdAsync();
        var d = await db.Dersler.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.BolumId == bolumId);
        if (d == null) return NotFound();
        return View("Form", new DersFormVM { Id = d.Id, BolumId = d.BolumId, Kod = d.Kod, Ad = d.Ad, Bolumler = await BolumSecenekleriAsync() });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kaydet(DersFormVM model)
    {
        model.BolumId = await BolumIdAsync();
        if (model.Id is int mevcut && !await DersBolumdeMiAsync(mevcut)) return Forbid();
        if (ModelState.IsValid)
        {
            var sonuc = await servis.DersKaydetAsync(model.Id, model.BolumId!.Value, model.Kod, model.Ad, User.Id());
            if (sonuc.Basarili)
            {
                Bildir(sonuc);
                return RedirectToAction(nameof(Index), new { bolumId = model.BolumId });
            }
            ModelState.AddModelError("", sonuc.Mesaj);
        }

        model.Bolumler = await BolumSecenekleriAsync();
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        if (!await DersBolumdeMiAsync(id)) return Forbid();
        Bildir(await servis.DersSilAsync(id, User.Id()));
        return RedirectToAction(nameof(Index));
    }

    // ---------- Dönemlik açılışlar ----------

    /// <summary>Üst çubukta seçili dönemin açılışları. donemId ile gelinirse (ör. Dönemler sayfasından)
    /// önce o dönem seçilir; böylece sayfada tek bir dönem seçici olur.</summary>
    public async Task<IActionResult> Acilislar(int? donemId)
    {
        if (donemId != null)
        {
            donemBaglami.Sec(donemId.Value);
            return RedirectToAction(nameof(Acilislar));
        }

        var donem = await donemBaglami.SeciliDonemAsync();
        if (donem == null)
        {
            TempData["Hata"] = "Dekanlığın önce bir dönem açması gerekiyor.";
            return RedirectToAction(nameof(Index));
        }

        var bolumId = await BolumIdAsync();
        var acilislar = await db.DersAcilislari.AsNoTracking()
            .Where(a => a.DonemId == donem.Id && a.Ders.BolumId == bolumId)
            .OrderBy(a => a.Ders.Kod)
            .Select(a => new AcilisSatiriVM
            {
                Id = a.Id,
                Kod = a.Ders.Kod,
                Ad = a.Ders.Ad,
                Bolum = a.Ders.Bolum.Ad,
                Egitmenler = a.Egitmenler.Select(e => e.Kullanici.AdSoyad).ToList(),
                OgrenciSayisi = a.Kayitlar.Count,
                SinavSayisi = a.Sinavlar.Count,
                CiktiSayisi = a.OgrenmeCiktilari.Count(c => c.KaldirilmaTarihi == null)
            })
            .ToListAsync();

        var donemler = await donemBaglami.TumDonemlerAsync();
        return View(new AcilislarVM
        {
            Donem = donem,
            Acilislar = acilislar,
            KaynakDonemler = donemler.Where(d => d.Id != donem.Id).Select(d => new SelectListItem(d.Ad, d.Id.ToString())).ToList(),
            AcilabilirDersler = await db.Dersler.AsNoTracking()
                .Where(d => d.BolumId == bolumId && !d.Acilislar.Any(a => a.DonemId == donem.Id))
                .OrderBy(d => d.Kod)
                .Select(d => new SelectListItem($"{d.Kod} — {d.Ad}", d.Id.ToString()))
                .ToListAsync(),
            EgitmenAdaylari = await servis.EgitmenAdaylari().AsNoTracking()
                .OrderBy(u => u.AdSoyad)
                .Select(u => new SelectListItem((u.Unvan != null ? u.Unvan + " " : "") + u.AdSoyad, u.Id.ToString()))
                .ToListAsync()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AcilisEkle(int donemId, int dersId, int? egitmenId)
    {
        if (!await DersBolumdeMiAsync(dersId)) return Forbid();
        Bildir(await servis.AcilisEkleAsync(dersId, donemId, egitmenId is int e ? [e] : [], User.Id()));
        return RedirectToAction(nameof(Acilislar));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AcilisSil(int id)
    {
        if (!await AcilisBolumdeMiAsync(id)) return Forbid();
        Bildir(await servis.AcilisSilAsync(id, User.Id()));
        return RedirectToAction(nameof(Acilislar));
    }

    /// <summary>Bu dönemin öğrenme çıktısı olmayan dersleri için çıktıları Bologna'dan getirir.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> BolognaAktar(int donemId, [FromServices] BolognaAktarimServisi aktarim)
    {
        var s = await aktarim.DonemCiktilariniAktarAsync(donemId, User.Id(), HttpContext.RequestAborted, await BolumIdAsync());
        if (s.Aktarilanlar.Count > 0)
            TempData["Basari"] = $"{s.Aktarilanlar.Count} dersin öğrenme çıktıları Bologna'dan aktarıldı: {string.Join(", ", s.Aktarilanlar)}.";
        else if (s.Sorunlular.Count == 0)
            TempData["Bilgi"] = "Aktarılacak ders yok: bu dönemin bütün derslerinde öğrenme çıktısı zaten tanımlı.";
        if (s.Sorunlular.Count > 0)
            TempData["Hata"] = $"{s.Sorunlular.Count} ders aktarılamadı — {string.Join("; ", s.Sorunlular)}";
        return RedirectToAction(nameof(Acilislar));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kopyala(int kaynakDonemId, int donemId)
    {
        Bildir(await servis.AcilislariKopyalaAsync(kaynakDonemId, donemId, User.Id(), await BolumIdAsync()));
        return RedirectToAction(nameof(Acilislar));
    }

    [HttpGet]
    public async Task<IActionResult> Egitmenler(int id)
    {
        if (!await AcilisBolumdeMiAsync(id)) return Forbid();
        var a = await db.DersAcilislari.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.Id, x.Ders.Kod, x.Ders.Ad, x.DonemId, Secili = x.Egitmenler.Select(e => e.KullaniciId).ToList() })
            .FirstOrDefaultAsync();
        if (a == null) return NotFound();

        var donem = await db.Donemler.AsNoTracking().FirstAsync(d => d.Id == a.DonemId);
        var adaylar = await servis.EgitmenAdaylari().AsNoTracking()
            .OrderBy(u => u.AdSoyad)
            .Select(u => new EgitmenAdayiVM
            {
                Id = u.Id,
                GorunenAd = (u.Unvan != null ? u.Unvan + " " : "") + u.AdSoyad,
                Bolum = u.Bolum != null ? u.Bolum.Ad : null
            })
            .ToListAsync();
        adaylar.ForEach(x => x.Secili = a.Secili.Contains(x.Id));

        return View(new EgitmenSecimiVM
        {
            AcilisId = a.Id,
            DersKodu = a.Kod,
            DersAdi = a.Ad,
            DonemAdi = donem.Ad,
            Adaylar = adaylar
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Egitmenler(int id, List<int> egitmenIdleri)
    {
        if (!await AcilisBolumdeMiAsync(id)) return Forbid();
        Bildir(await servis.EgitmenleriGuncelleAsync(id, egitmenIdleri, User.Id()));
        return RedirectToAction(nameof(Acilislar));
    }

    // ---------- Bologna'dan ders aktarımı ----------

    /// <summary>Bölümün Bologna ders planını katalogla karşılaştırır: yeni, değişen ve güncel dersler. Hiçbir şey kaydetmez.</summary>
    [HttpGet]
    public async Task<IActionResult> Bologna([FromServices] BolognaDersAktarimServisi aktarim, string? yariyil)
    {
        var donem = await donemBaglami.SeciliDonemAsync();
        if (donem == null)
        {
            TempData["Hata"] = "Dekanlığın önce bir dönem açması gerekiyor.";
            return RedirectToAction(nameof(Index));
        }
        var bolumId = await BolumIdAsync();
        var (satirlar, hata) = await aktarim.OnizleAsync(bolumId, donem.Id, HttpContext.RequestAborted);
        return View(new BolognaDersAktarimVM
        {
            Donem = donem,
            BolumAdi = await db.Bolumler.Where(b => b.Id == bolumId).Select(b => b.Ad).FirstAsync(),
            Satirlar = satirlar ?? [],
            Hata = hata,
            // Varsayılan: seçili dönemin yarıyılındaki dersler (güz döneminde güz dersleri)
            Yariyil = yariyil ?? (donem.Yariyil == Domain.Enums.Yariyil.Bahar ? "bahar" : "guz")
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> BolognaDersleriAktar([FromServices] BolognaDersAktarimServisi aktarim, List<string> kodlar, bool donemdeAc)
    {
        var donem = await donemBaglami.SeciliDonemAsync();
        if (donem == null) return RedirectToAction(nameof(Index));
        if (kodlar.Count == 0)
        {
            TempData["Hata"] = "Aktarılacak ders seçin.";
            return RedirectToAction(nameof(Bologna));
        }

        var s = await aktarim.AktarAsync(await BolumIdAsync(), donem.Id, kodlar, donemdeAc, User.Id(), HttpContext.RequestAborted);
        var parcalar = new List<string>();
        if (s.Eklenen > 0) parcalar.Add($"{s.Eklenen} ders kataloğa eklendi");
        if (s.Guncellenen > 0) parcalar.Add($"{s.Guncellenen} dersin bilgileri güncellendi");
        if (s.Acilan > 0) parcalar.Add($"{s.Acilan} ders {donem.Ad} döneminde açıldı");
        if (s.EgitmenAtanan > 0) parcalar.Add($"{s.EgitmenAtanan} derse koordinatörü sorumlu olarak atandı");
        if (s.CiktiAktarilan > 0) parcalar.Add($"{s.CiktiAktarilan} öğrenme çıktısı getirildi");
        TempData[parcalar.Count > 0 ? "Basari" : "Bilgi"] = parcalar.Count > 0 ? string.Join(", ", parcalar) + "." : "Değişiklik yapılmadı.";
        if (s.Sorunlar.Count > 0) TempData["Hata"] = string.Join("; ", s.Sorunlar);
        return RedirectToAction(donemdeAc ? nameof(Acilislar) : nameof(Index));
    }

    private async Task<List<SelectListItem>> BolumSecenekleriAsync()
    {
        var bolumId = await BolumIdAsync();
        return await db.Bolumler.AsNoTracking().Where(b => b.Id == bolumId)
            .Select(b => new SelectListItem(b.Ad, b.Id.ToString()))
            .ToListAsync();
    }
}
