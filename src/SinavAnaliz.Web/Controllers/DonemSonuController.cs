using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services.Analiz;
using SinavAnaliz.Services.Yetki;
using SinavAnaliz.Web.Altyapi;
using SinavAnaliz.Web.ViewModels;

namespace SinavAnaliz.Web.Controllers;

/// <summary>Dönem sonu başarı notları, harf notu dağılımı ve OBİS'e aktarım dosyası.</summary>
public class DonemSonuController(AppDbContext db, YetkiServisi yetki, DonemSonuServisi servis) : Controller
{
    /// <param name="id">Ders açılışı</param>
    /// <param name="indir">Az önce oluşturulan aktarımın Id'si: sayfa açılınca dosya indirilir.</param>
    public async Task<IActionResult> Index(int id, int? indir)
    {
        if (!await yetki.GorebilirMiAsync(User, id)) return Forbid();

        var ders = await db.DersAcilislari.AsNoTracking().Where(a => a.Id == id)
            .Select(a => new { a.Ders.Kod, a.Ders.Ad, a.Donem.AkademikYil, a.Donem.Yariyil, a.KesinlesmeTarihi })
            .FirstOrDefaultAsync();
        if (ders == null) return NotFound();

        return View(new DonemSonuVM
        {
            AcilisId = id,
            DersKodu = ders.Kod,
            DersAdi = ders.Ad,
            DonemAdi = $"{ders.AkademikYil} {(ders.Yariyil == Yariyil.Guz ? "Güz" : ders.Yariyil == Yariyil.Bahar ? "Bahar" : "Yaz")}",
            Tablo = await servis.HesaplaAsync(id),
            Yazabilir = await yetki.EgitmenMiAsync(User, id),
            KilitAcabilir = await yetki.KilitAcabilirMiAsync(User, id),
            KesinlesmeTarihi = ders.KesinlesmeTarihi,
            IndirilecekAktarimId = indir
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Aktar(int id)
    {
        // Kesinleşmiş derste de aktarım alınabilir: notlar değişmediği için aynı dosya çıkar.
        if (!await yetki.EgitmenMiAsync(User, id)) return Forbid();

        var (sonuc, aktarimId) = await servis.ObisAktarAsync(id, User.Id());
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index), new { id, indir = aktarimId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kesinlestir(int id)
    {
        // Yardımcı da kesinleştirebilir (hocanın PDF'i: sorumluyla aynı değerlendirme işlemleri); işlem kendi adıyla kaydedilir.
        if (!await yetki.EgitmenMiAsync(User, id)) return Forbid();
        return Don(await servis.KesinlestirAsync(id, User.Id()), id);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> KilidiAc(int id, string? gerekce)
    {
        if (!await yetki.KilitAcabilirMiAsync(User, id)) return Forbid();
        return Don(await servis.KilidiAcAsync(id, gerekce, User.Id()), id);
    }

    private IActionResult Don(SinavAnaliz.Services.IslemSonucu sonuc, int id)
    {
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index), new { id });
    }

    /// <summary>Kayıtlı bir aktarımın Excel dosyası (her zaman aktarım anındaki notlar).</summary>
    public async Task<IActionResult> Dosya(int id)
    {
        var aktarim = await db.ObisAktarimlari.AsNoTracking().Include(a => a.DersAcilis).ThenInclude(a => a.Ders)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (aktarim == null) return NotFound();
        if (!await yetki.GorebilirMiAsync(User, aktarim.DersAcilisId)) return Forbid();

        var icerik = DonemSonuServisi.ObisExceli(aktarim, $"{aktarim.DersAcilis.Ders.Kod} {aktarim.DersAcilis.Ders.Ad} — dönem sonu notları");
        return File(icerik, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", aktarim.DosyaAdi);
    }
}
