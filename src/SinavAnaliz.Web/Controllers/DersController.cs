using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services.Bologna;
using SinavAnaliz.Services.Dosya;
using SinavAnaliz.Services.Sinavlar;
using SinavAnaliz.Services.Yonetim;
using SinavAnaliz.Services.Yetki;
using SinavAnaliz.Web.Altyapi;
using SinavAnaliz.Web.ViewModels;

namespace SinavAnaliz.Web.Controllers;

/// <summary>Bir ders açılışının sayfası: sınıf listesi (ileride sınavlar ve öğrenme çıktıları).</summary>
public class DersController(
    AppDbContext db,
    YetkiServisi yetki,
    SinifListesiServisi sinifListesi,
    OgrenmeCiktisiServisi ciktilar,
    DersServisi dersler,
    BolognaServisi bologna) : Controller
{
    /// <summary>Yüklenebilecek en büyük sınıf listesi dosyası.</summary>
    private const long EnBuyukExcelBoyutu = 5 * 1024 * 1024;

    public async Task<IActionResult> Detay(int id)
    {
        if (!await yetki.GorebilirMiAsync(User, id)) return Forbid();

        var model = await db.DersAcilislari.AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new DersDetayVM
            {
                AcilisId = a.Id,
                Kod = a.Ders.Kod,
                Ad = a.Ders.Ad,
                DonemAdi = a.Donem.AkademikYil + " " + (a.Donem.Yariyil == Yariyil.Guz ? "Güz" : a.Donem.Yariyil == Yariyil.Bahar ? "Bahar" : "Yaz"),
                KesinlesmeTarihi = a.KesinlesmeTarihi,
                Egitmenler = a.Egitmenler.Where(e => !e.Yardimci).Select(e => e.Kullanici.AdSoyad).ToList(),
                Yardimcilar = a.Egitmenler.Where(e => e.Yardimci).OrderBy(e => e.Kullanici.AdSoyad)
                    .Select(e => new EkipUyesiVM(e.KullaniciId, e.Kullanici.AdSoyad)).ToList(),
                Sinavlar = a.Sinavlar.OrderBy(s => s.Tur).Select(s => new SinavKartiVM
                {
                    Id = s.Id,
                    Tur = s.Tur,
                    SoruTipi = s.SoruTipi,
                    Durum = s.Durum,
                    RaporDurumu = s.RaporDurumu,
                    Katilan = s.Sonuclar.Count(r => !r.Girmedi),
                    Ortalama = s.Sonuclar.Where(r => !r.Girmedi).Average(r => (decimal?)(r.DuzeltilmisPuan ?? r.HesaplananPuan))
                }).ToList(),
                Ciktilar = a.OgrenmeCiktilari.OrderBy(c => c.SiraNo)
                    .Select(c => new CiktiSatiriVM
                    {
                        Id = c.Id, SiraNo = c.SiraNo, Aciklama = c.Aciklama,
                        Kaldirildi = c.KaldirilmaTarihi != null,
                        Kullaniliyor = c.Eslesmeler.Any() || db.OgrenmeCiktilari.Any(k => k.KaynakCiktiId == c.Id)
                    }).ToList(),
                Ogrenciler = a.Kayitlar.OrderBy(k => k.Ogrenci.Numara).Select(k => new DersOgrenciSatiriVM
                {
                    Numara = k.Ogrenci.Numara,
                    AdSoyad = k.Ogrenci.AdSoyad,
                    OgretimTuru = k.OgretimTuru
                }).ToList()
            })
            .FirstOrDefaultAsync();
        if (model == null) return NotFound();

        model.Yazabilir = await yetki.DegistirebilirMiAsync(User, id);
        // Dersin öğretim elemanı olmayan (bölüm başkanı, dekan) yalnızca bölüm başkanlığına gönderilmiş raporları görür.
        if (!await yetki.EgitmenMiAsync(User, id))
            model.Sinavlar = model.Sinavlar.Where(s => s.RaporDurumu != RaporDurumu.Taslak).ToList();
        model.Arsiv = await yetki.ArsivMiAsync(id);
        model.Sorumlu = await yetki.SorumluMuAsync(User, id);
        if (model.Sorumlu)
            model.YardimciAdaylari = await dersler.EgitmenAdaylari()
                .Where(u => !db.DersEgitmenleri.Any(e => e.DersAcilisId == id && e.KullaniciId == u.Id))
                .OrderBy(u => u.AdSoyad).Select(u => new EkipUyesiVM(u.Id, u.AdSoyad)).ToListAsync();
        model.Bilesenler = await db.NotBilesenleri.AsNoTracking().Where(b => b.DersAcilisId == id).OrderBy(b => b.Grup).ThenBy(b => b.Id)
            .Select(b => new BilesenKartiVM(b.Ad, b.Grup, b.Agirlik, b.Puanlar.Count())).ToListAsync();
        model.BonusAlan = await db.BonusPuanlari.CountAsync(b => b.DersAcilisId == id && b.Puan > 0);
        if (model.Yazabilir && model.Ciktilar.Count == 0)
            model.OncekiDonemCiktilari = await ciktilar.OncekiDonemAsync(id);
        return View(model);
    }

    // ---------- Bologna'dan öğrenme çıktıları ----------

    /// <summary>Dersin Bologna'daki bilgilerini ve öğrenme çıktılarını önizler; hiçbir şey kaydetmez.</summary>
    [HttpGet]
    public async Task<IActionResult> Bologna(int id)
    {
        if (!await yetki.DegistirebilirMiAsync(User, id)) return Forbid();
        var model = await BolognaModeliAsync(id);
        return model == null ? NotFound() : View(model);
    }

    /// <summary>Bologna'daki çıktıları yeniden çekip eksikleri ekler ve sırayı Bologna'ya göre düzeltir (soru eşleşmeleri korunur).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> BolognaAktar(int id)
    {
        if (!await yetki.DegistirebilirMiAsync(User, id)) return Forbid();
        var model = await BolognaModeliAsync(id);
        if (model == null) return NotFound();
        if (model.Ders == null)
        {
            TempData["Hata"] = model.Hata;
            return RedirectToAction(nameof(Bologna), new { id });
        }

        var (eklenen, degisen) = await ciktilar.BolognaPlaniniUygulaAsync(id, model.Ders.Ciktilar, User.Id());
        var parcalar = new List<string>();
        if (eklenen > 0) parcalar.Add($"{eklenen} öğrenme çıktısı eklendi");
        if (degisen > 0) parcalar.Add($"{degisen} çıktının sırası Bologna'ya göre düzeltildi");
        TempData[parcalar.Count > 0 ? "Basari" : "Bilgi"] = parcalar.Count > 0
            ? $"Bologna'dan aktarıldı: {string.Join(", ", parcalar)}."
            : "Dersin çıktıları ve sırası Bologna ile zaten aynı; bir şey değişmedi.";
        return RedirectToAction(nameof(Detay), null, new { id }, "ogrenme-ciktilari");
    }

    private async Task<BolognaOnizlemeVM?> BolognaModeliAsync(int acilisId)
    {
        var acilis = await db.DersAcilislari.AsNoTracking().Where(a => a.Id == acilisId)
            .Select(a => new { a.Ders.Kod, a.Ders.Ad, a.Ders.Bolum.BolognaAdresi, BolumAdi = a.Ders.Bolum.Ad })
            .FirstOrDefaultAsync();
        if (acilis == null) return null;

        var model = new BolognaOnizlemeVM
        {
            AcilisId = acilisId, DersKodu = acilis.Kod, DersAdi = acilis.Ad,
            MevcutCiktilar = (await db.OgrenmeCiktilari.Where(c => c.DersAcilisId == acilisId).Select(c => c.Aciklama).ToListAsync())
                .Select(OgrenmeCiktisiServisi.Karsilastirma).ToHashSet()
        };
        if (acilis.BolognaAdresi == null)
        {
            model.Hata = $"{acilis.BolumAdi} bölümünün Bologna adresi tanımlı değil. Dekanlık Yönetim → Bölümler ekranından ekleyebilir.";
            return model;
        }

        model.SayfaAdresi = $"{BolognaServisi.SiteAdresi}{acilis.BolognaAdresi}/dersler";
        (model.Ders, model.Hata) = await bologna.DersGetirAsync(acilis.BolognaAdresi, acilis.Kod, HttpContext.RequestAborted);
        if (model.Ders != null) model.Plan = await ciktilar.BolognaPlaniAsync(acilisId, model.Ders.Ciktilar);
        return model;
    }

    // ---------- Yardımcı öğretim elemanı ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> YardimciEkle(int id, int kullaniciId)
    {
        if (!await yetki.SorumluMuAsync(User, id)) return Forbid();
        var sonuc = await dersler.YardimciEkleAsync(id, kullaniciId, User.Id());
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), null, new { id }, "ders-ekibi");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> YardimciKaldir(int id, int kullaniciId)
    {
        if (!await yetki.SorumluMuAsync(User, id)) return Forbid();
        var sonuc = await dersler.YardimciKaldirAsync(id, kullaniciId, User.Id());
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), null, new { id }, "ders-ekibi");
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(EnBuyukExcelBoyutu)]
    public async Task<IActionResult> SinifListesiYukle(int id, OgretimTuru tur, IFormFile? dosya)
    {
        if (!await yetki.DegistirebilirMiAsync(User, id)) return Forbid();

        if (dosya == null || dosya.Length == 0)
        {
            TempData["Hata"] = "Bir Excel dosyası seçin.";
            return RedirectToAction(nameof(Detay), new { id });
        }
        if (!dosya.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            TempData["Hata"] = "Yalnızca .xlsx dosyası yüklenebilir. Eski .xls dosyasını Excel'de '.xlsx' olarak kaydedin.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        SinifListesiSonucu okuma;
        await using (var akis = dosya.OpenReadStream())
            okuma = SinifListesiOkuyucu.Oku(akis);

        if (okuma.Ogrenciler.Count == 0)
        {
            TempData["Hata"] = string.Join(" ", okuma.Uyarilar.DefaultIfEmpty("Dosyada öğrenci bulunamadı."));
            return RedirectToAction(nameof(Detay), new { id });
        }

        var (sonuc, _) = await sinifListesi.AktarAsync(id, tur, okuma.Ogrenciler, User.Id());
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        if (okuma.Uyarilar.Count > 0)
            TempData["Uyarilar"] = string.Join("\n", okuma.Uyarilar.Take(20));
        if (okuma.SutunBilgisi != null)
            TempData["Bilgi"] = $"{dosya.FileName} — {okuma.SutunBilgisi}";

        return RedirectToAction(nameof(Detay), new { id });
    }
}
