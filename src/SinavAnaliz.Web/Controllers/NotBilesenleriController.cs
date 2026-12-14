using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services;
using SinavAnaliz.Services.Analiz;
using SinavAnaliz.Services.Yetki;
using SinavAnaliz.Web.Altyapi;
using SinavAnaliz.Web.ViewModels;

namespace SinavAnaliz.Web.Controllers;

/// <summary>
/// Dersin değerlendirme bileşenleri: proje, ödev, kısa sınav gibi sınav dışı notlar, grup içi ağırlıklar ve bonus.
/// Dersin öğretim elemanları (yardımcı dahil) düzenler; ders kesinleşmişse ya da dönem kapalıysa salt okunur.
/// </summary>
public class NotBilesenleriController(AppDbContext db, YetkiServisi yetki, NotBileseniServisi servis) : Controller
{
    public async Task<IActionResult> Index(int id)
    {
        if (!await yetki.GorebilirMiAsync(User, id)) return Forbid();
        var ders = await db.DersAcilislari.AsNoTracking().Where(a => a.Id == id)
            .Select(a => new { a.Ders.Kod, a.Ders.Ad }).FirstOrDefaultAsync();
        if (ders == null) return NotFound();

        var yapi = await servis.YapiAsync(id);
        var bilesenIdleri = yapi.Bilesenler.Select(b => b.Id).ToList();
        var puanlar = await db.BilesenPuanlari.AsNoTracking().Where(p => bilesenIdleri.Contains(p.NotBileseniId))
            .ToDictionaryAsync(p => $"{p.NotBileseniId}_{p.OgrenciId}", p => p.Puan);
        var bonuslar = await db.BonusPuanlari.AsNoTracking().Where(b => b.DersAcilisId == id).ToDictionaryAsync(b => b.OgrenciId, b => b.Puan);
        var ogrenciler = await db.DersKayitlari.AsNoTracking().Where(k => k.DersAcilisId == id).OrderBy(k => k.Ogrenci.Numara)
            .Select(k => new BilesenOgrenciVM { OgrenciId = k.OgrenciId, Numara = k.Ogrenci.Numara, AdSoyad = k.Ogrenci.AdSoyad }).ToListAsync();

        return View(new NotBilesenleriVM
        {
            AcilisId = id, DersKodu = ders.Kod, DersAdi = ders.Ad, Yapi = yapi,
            Puanlar = puanlar, Bonuslar = bonuslar, Ogrenciler = ogrenciler,
            Yazabilir = await yetki.DegistirebilirMiAsync(User, id)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(int id, DegerlendirmeGrubu grup, string? ad, int agirlik)
    {
        if (!await yetki.DegistirebilirMiAsync(User, id)) return Forbid();
        return Don(await servis.EkleAsync(id, grup, ad, agirlik, User.Id()), id);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id, int bilesenId)
    {
        if (!await yetki.DegistirebilirMiAsync(User, id)) return Forbid();
        if (!await db.NotBilesenleri.AnyAsync(b => b.Id == bilesenId && b.DersAcilisId == id)) return NotFound();
        return Don(await servis.SilAsync(bilesenId, User.Id()), id);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Agirliklar(int id, int vizeGrupIci, int finalGrupIci, Dictionary<int, int>? agirlik)
    {
        if (!await yetki.DegistirebilirMiAsync(User, id)) return Forbid();
        return Don(await servis.AgirliklariKaydetAsync(id, vizeGrupIci, finalGrupIci, agirlik ?? [], User.Id()), id);
    }

    /// <summary>Puan tablosu: "p_{bilesenId}_{ogrenciId}" ve "b_{ogrenciId}" alanları; ondalık virgülle yazılabilir.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Puanlar(int id)
    {
        if (!await yetki.DegistirebilirMiAsync(User, id)) return Forbid();
        var puanlar = new Dictionary<(int, int), decimal?>();
        var bonuslar = new Dictionary<int, decimal?>();
        foreach (var (anahtar, deger) in Request.Form)
        {
            var parca = anahtar.Split('_');
            var bilesen = parca is ["p", var b, var o] && int.TryParse(b, out _) && int.TryParse(o, out _);
            var bonus = parca is ["b", var o2] && int.TryParse(o2, out _);
            if (!bilesen && !bonus) continue;
            if (!Sayi.TryParse(deger.ToString(), out var puan)) return Don(IslemSonucu.Hata($"Geçersiz puan: \"{deger}\". Sayı girin (ör. 85 ya da 72,5)."), id);
            if (bilesen) puanlar[(int.Parse(parca[1]), int.Parse(parca[2]))] = puan;
            else bonuslar[int.Parse(parca[1])] = puan;
        }
        return Don(await servis.PuanlariKaydetAsync(id, puanlar, bonuslar, User.Id()), id);
    }

    private IActionResult Don(IslemSonucu sonuc, int id)
    {
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index), new { id });
    }

    /// <summary>Boş metin null (puan yok) döner; Türkçe virgül ve nokta kabul edilir.</summary>
    private static class Sayi
    {
        public static bool TryParse(string metin, out decimal? deger)
        {
            deger = null;
            metin = metin.Trim();
            if (metin.Length == 0) return true;
            if (!decimal.TryParse(metin.Replace(',', '.'), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var d))
                return false;
            deger = d;
            return true;
        }
    }
}
