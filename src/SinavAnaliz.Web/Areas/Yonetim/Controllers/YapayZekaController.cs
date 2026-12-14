using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services;
using SinavAnaliz.Services.YapayZeka;
using SinavAnaliz.Web.Altyapi;

namespace SinavAnaliz.Web.Areas.Yonetim.Controllers;

/// <summary>
/// Bilgi işlemin yapay zekâ ayarı: Gemini API anahtarı şifreli saklanır, ekranda hiçbir zaman geri gösterilmez.
/// Anahtar yoksa ya da servis kapatılırsa yapay zekâ düğmeleri hata verir, manuel işlemler çalışmaya devam eder.
/// </summary>
[Authorize(Roles = Roller.SistemYoneticisi)]
public class YapayZekaController(AppDbContext db, YapayZekaServisi yapayZeka, IslemKaydiServisi islemKaydi) : YonetimController
{
    public async Task<IActionResult> Index()
    {
        var a = await db.YapayZekaAyarlari.AsNoTracking().FirstOrDefaultAsync() ?? new YapayZekaAyari();
        ViewBag.Hazir = await yapayZeka.HazirMiAsync();
        return View(a);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(bool acik, string? model, string? apiAnahtari, bool anahtariSil)
    {
        var a = await db.YapayZekaAyarlari.FirstOrDefaultAsync();
        if (a == null) db.YapayZekaAyarlari.Add(a = new YapayZekaAyari());
        a.Saglayici = acik ? YapayZekaSaglayici.Gemini : YapayZekaSaglayici.Yok;
        a.Model = string.IsNullOrWhiteSpace(model) ? null : model.Trim();
        if (anahtariSil) a.SifreliApiAnahtari = null;
        else if (!string.IsNullOrWhiteSpace(apiAnahtari)) a.SifreliApiAnahtari = yapayZeka.Sifrele(apiAnahtari.Trim());
        a.GuncellemeTarihi = DateTime.Now;
        islemKaydi.Ekle(User.Id(), "Yapay zekâ ayarı güncellendi",
            $"{(acik ? "Açık" : "Kapalı")}, model: {a.Model ?? YapayZekaServisi.VarsayilanModel}{(anahtariSil ? ", anahtar silindi" : string.IsNullOrWhiteSpace(apiAnahtari) ? "" : ", yeni anahtar girildi")}");
        await db.SaveChangesAsync();
        TempData["Basari"] = "Yapay zekâ ayarı kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Dene()
    {
        var (metin, hata) = await yapayZeka.UretAsync(new YapayZekaIstegi("Kısa ve Türkçe yanıt ver.", "Bağlantı testi: yalnızca \"Tamam\" yaz."));
        TempData[hata == null ? "Basari" : "Hata"] = hata ?? $"Bağlantı çalışıyor. Servisin yanıtı: {metin}";
        return RedirectToAction(nameof(Index));
    }
}
