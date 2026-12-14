using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services.Dosya;
using SinavAnaliz.Web.Altyapi;
using SinavAnaliz.Web.ViewModels;

namespace SinavAnaliz.Web.Controllers;

/// <summary>
/// Optik form ana şablonu: dekanlık oluşturur, bir optik dosyayla dener ve yürürlüğe koyar.
/// "Dene" ekranı, gerçek bir optik dosyasının bir formatla nasıl okunduğunu kaydetmeden gösterir.
/// </summary>
[Authorize(Roles = Roller.Dekan)]
public class OptikFormController(AppDbContext db, OptikFormServisi servis) : Controller
{
    private const long EnBuyukOptikBoyutu = 2 * 1024 * 1024;

    private bool OnerebilirMi => User.IsInRole(Roller.Dekan);

    public async Task<IActionResult> Index()
    {
        var hepsi = await db.OptikFormSablonlari.AsNoTracking()
            .Include(s => s.Oneren).Include(s => s.Onaylayan)
            .OrderByDescending(s => s.OneriTarihi)
            .ToListAsync();

        return View(new OptikFormlarVM
        {
            Yururlukte = hepsi.FirstOrDefault(s => s.Yururlukte),
            Bekleyen = hepsi.FirstOrDefault(s => s.OnayDurumu == OnayDurumu.Beklemede),
            Gecmis = hepsi.Where(s => !s.Yururlukte && s.OnayDurumu != OnayDurumu.Beklemede).ToList(),
            Dekan = User.IsInRole(Roller.Dekan),
            OnerebilirMi = OnerebilirMi
        });
    }

    [HttpGet]
    public async Task<IActionResult> Oner()
    {
        if (!OnerebilirMi) return Forbid();
        var mevcut = await servis.YururluktekiAsync();
        var model = mevcut != null ? OptikFormOneriVM.Sablondan(mevcut) : new OptikFormOneriVM();
        model.Ad = "";
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Oner(OptikFormOneriVM model)
    {
        if (!OnerebilirMi) return Forbid();
        if (!ModelState.IsValid) return View(model);

        var sonuc = await servis.OneriOlusturAsync(model.Sablona(), User.Id());
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError("", sonuc.Mesaj);
            return View(model);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Dekan)]
    public async Task<IActionResult> Karar(int id, bool onay, string? redGerekcesi)
    {
        var sonuc = await servis.KararVerAsync(id, User.Id(), onay, redGerekcesi);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Dene(int? sablonId) => View(await DenemeModeliAsync(sablonId));

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(EnBuyukOptikBoyutu)]
    public async Task<IActionResult> Dene(int? sablonId, IFormFile? dosya)
    {
        var model = await DenemeModeliAsync(sablonId);
        var sablon = model.Sablonlar.FirstOrDefault(s => s.Id == model.SablonId);
        if (sablon == null || dosya == null || dosya.Length == 0)
        {
            ModelState.AddModelError("", "Bir format ve optik dosyası (.txt) seçin.");
            return View(model);
        }

        using var bellek = new MemoryStream();
        await dosya.CopyToAsync(bellek);
        model.Sonuc = OptikDosyaOkuyucu.Oku(bellek.ToArray(), sablon);
        model.DosyaAdi = dosya.FileName;
        return View(model);
    }

    private async Task<OptikDenemeVM> DenemeModeliAsync(int? sablonId)
    {
        // Denemede yürürlükteki ve onay bekleyen formatlar seçilebilir.
        var sablonlar = await db.OptikFormSablonlari.AsNoTracking()
            .Where(s => s.Yururlukte || s.OnayDurumu == OnayDurumu.Beklemede)
            .OrderByDescending(s => s.Yururlukte)
            .ToListAsync();
        return new OptikDenemeVM
        {
            Sablonlar = sablonlar,
            SablonId = sablonId ?? sablonlar.FirstOrDefault()?.Id
        };
    }
}
