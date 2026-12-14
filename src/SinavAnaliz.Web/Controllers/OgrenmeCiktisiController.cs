using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Services;
using SinavAnaliz.Services.Sinavlar;
using SinavAnaliz.Services.Yetki;
using SinavAnaliz.Web.Altyapi;

namespace SinavAnaliz.Web.Controllers;

/// <summary>Dersin öğrenme çıktılarını ekleme, düzenleme, silme ve önceki dönemden kopyalama. Yalnızca dersin eğitmeni.</summary>
public class OgrenmeCiktisiController(AppDbContext db, YetkiServisi yetki, OgrenmeCiktisiServisi servis) : Controller
{
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(int acilisId, string? metin, string? donusAdresi)
    {
        if (!await yetki.DegistirebilirMiAsync(User, acilisId)) return Forbid();
        return Don(await servis.EkleAsync(acilisId, metin ?? "", User.Id()), acilisId, donusAdresi);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kopyala(int acilisId, string? donusAdresi)
    {
        if (!await yetki.DegistirebilirMiAsync(User, acilisId)) return Forbid();
        return Don(await servis.OncekiDonemdenKopyalaAsync(acilisId, User.Id()), acilisId, donusAdresi);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Guncelle(int id, string? aciklama)
    {
        var acilisId = await AcilisIdAsync(id);
        if (acilisId == null) return NotFound();
        if (!await yetki.DegistirebilirMiAsync(User, acilisId.Value)) return Forbid();
        return Don(await servis.GuncelleAsync(id, aciklama ?? "", User.Id()), acilisId.Value, null);
    }

    /// <summary>Sürükle-bırak sıralaması: kullanımdaki çıktıların yeni sırası. Yanıtta her çıktının yeni kodu döner.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sirala(int acilisId, int[] idler)
    {
        if (!await yetki.DegistirebilirMiAsync(User, acilisId)) return Forbid();
        var sonuc = await servis.SiralaAsync(acilisId, idler, User.Id());
        var kodlar = await db.OgrenmeCiktilari.Where(c => c.DersAcilisId == acilisId).Select(c => new { c.Id, c.SiraNo }).ToListAsync();
        return Json(new { basarili = sonuc.Basarili, mesaj = sonuc.Mesaj, kodlar = kodlar.Select(c => new { id = c.Id, kod = $"ÖÇ{c.SiraNo}" }) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kaldir(int id, bool kaldir = true)
    {
        var acilisId = await AcilisIdAsync(id);
        if (acilisId == null) return NotFound();
        if (!await yetki.DegistirebilirMiAsync(User, acilisId.Value)) return Forbid();
        return Don(await servis.KullanimdanKaldirAsync(id, kaldir, User.Id()), acilisId.Value, null);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var acilisId = await AcilisIdAsync(id);
        if (acilisId == null) return NotFound();
        if (!await yetki.DegistirebilirMiAsync(User, acilisId.Value)) return Forbid();
        return Don(await servis.SilAsync(id, User.Id()), acilisId.Value, null);
    }

    private Task<int?> AcilisIdAsync(int ciktiId) =>
        db.OgrenmeCiktilari.Where(c => c.Id == ciktiId).Select(c => (int?)c.DersAcilisId).FirstOrDefaultAsync();

    private IActionResult Don(IslemSonucu sonuc, int acilisId, string? donusAdresi)
    {
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return Url.IsLocalUrl(donusAdresi)
            ? Redirect(donusAdresi)
            : Redirect(Url.Action("Detay", "Ders", new { id = acilisId }) + "#ogrenme-ciktilari");
    }
}
