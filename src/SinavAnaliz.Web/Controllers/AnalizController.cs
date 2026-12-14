using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Services.Analiz;
using SinavAnaliz.Services.Yetki;
using SinavAnaliz.Web.ViewModels;

namespace SinavAnaliz.Web.Controllers;

/// <summary>Sınav analizi: istatistikler, soru (madde) analizi ve öğrenme çıktısı başarısı. Dersi görebilen herkes okuyabilir.</summary>
public class AnalizController(AppDbContext db, YetkiServisi yetki, AnalizServisi analiz, SinavAnaliz.Services.YapayZeka.YapayZekaServisi yapayZeka) : Controller
{
    public async Task<IActionResult> Sinav(int id)
    {
        var sinav = await db.Sinavlar.AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new
            {
                s.Id, s.DersAcilisId, s.Tur, s.SoruTipi, s.Durum, s.DersAcilis.Ders.Kod, s.DersAcilis.Ders.Ad,
                s.RaporDurumu, s.RaporGonderimTarihi, s.RaporBaskanNotu, s.GenelDegerlendirme, s.GenelDegerlendirmeYapayZeka
            })
            .FirstOrDefaultAsync();
        if (sinav == null) return NotFound();
        if (!await yetki.RaporuGorebilirMiAsync(User, sinav.Id)) return Forbid();

        var sonuc = await analiz.SinavAnaliziAsync(id);
        if (sonuc == null)
        {
            TempData["Hata"] = "Analiz için önce sınavın puanlarını girin.";
            return RedirectToAction("Detay", "Ders", new { id = sinav.DersAcilisId });
        }

        var ogrenciCevaplari = await db.SinavSonuclari.AsNoTracking().Where(r => r.SinavId == id).OrderBy(r => r.Ogrenci.Numara)
            .Select(r => new OgrenciCevaplariVM
            {
                Numara = r.Ogrenci.Numara, AdSoyad = r.Ogrenci.AdSoyad, Kitapcik = r.Kitapcik, Girmedi = r.Girmedi,
                Puan = r.Girmedi ? 0 : r.DuzeltilmisPuan ?? r.HesaplananPuan,
                Duzeltildi = !r.Girmedi && r.DuzeltilmisPuan != null,
                Sorular = r.SoruPuanlari.Select(p => new SoruCevabiVM(p.Soru.No, p.Cevap, p.Puan)).ToList()
            })
            .ToListAsync();

        return View(new SinavAnaliziVM
        {
            OgrenciCevaplari = ogrenciCevaplari,
            Baslik = new SinavBasligiVM
            {
                SinavId = sinav.Id, AcilisId = sinav.DersAcilisId, DersKodu = sinav.Kod, DersAdi = sinav.Ad,
                Tur = sinav.Tur, SoruTipi = sinav.SoruTipi, Durum = sinav.Durum
            },
            Analiz = sonuc,
            RaporDurumu = sinav.RaporDurumu,
            RaporGonderimTarihi = sinav.RaporGonderimTarihi,
            RaporBaskanNotu = sinav.RaporBaskanNotu,
            GenelDegerlendirme = sinav.GenelDegerlendirme,
            GenelDegerlendirmeYapayZeka = sinav.GenelDegerlendirmeYapayZeka,
            Yazabilir = await yetki.DegistirebilirMiAsync(User, sinav.DersAcilisId),
            Inceleyebilir = await yetki.RaporuInceleyebilirMiAsync(User, sinav.Id),
            YapayZekaHazir = await yapayZeka.HazirMiAsync(),
            Kitapciklar = (await db.SoruKitapciklari.AsNoTracking().Where(b => b.SinavId == id).OrderBy(b => b.Kitapcik)
                .Select(b => new { b.Kitapcik, b.DosyaAdi }).ToListAsync()).Select(b => (b.Kitapcik, b.DosyaAdi)).ToList()
        });
    }
}
