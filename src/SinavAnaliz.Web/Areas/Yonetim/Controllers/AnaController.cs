using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services.Hesap;
using SinavAnaliz.Services.Yetki;
using SinavAnaliz.Web.Areas.Yonetim.Models;

namespace SinavAnaliz.Web.Areas.Yonetim.Controllers;

/// <summary>Yönetim paneli genel bakış: her rol kendi kapsamındaki sayıları ve yapılacak işleri görür.</summary>
public class AnaController(AppDbContext db, SifreSifirlamaServisi sifreSifirlama, YetkiServisi yetki) : YonetimController
{
    public async Task<IActionResult> Index()
    {
        var k = await KapsamAsync();
        var aktif = await db.Donemler.AsNoTracking().FirstOrDefaultAsync(d => d.Aktif);
        var aktifDonemId = aktif?.Id ?? 0;
        var bolumAcilislari = db.DersAcilislari.Where(a => a.DonemId == aktifDonemId && a.Ders.BolumId == k.BolumId);

        return View(new AnaVM
        {
            Kapsam = k,
            AktifDonem = aktif,
            KullaniciSayisi = await yetki.YonetebildigiKullanicilar(k).CountAsync(u => u.Aktif),
            PasifKullaniciSayisi = await yetki.YonetebildigiKullanicilar(k).CountAsync(u => !u.Aktif),
            BolumSayisi = await yetki.YonetebildigiBolumler(k).CountAsync(),
            DersSayisi = k.BolumBaskani ? await db.Dersler.CountAsync(d => d.BolumId == k.BolumId) : 0,
            AktifDonemAcilisSayisi = k.BolumBaskani ? await bolumAcilislari.CountAsync() : 0,
            EgitmensizAcilisSayisi = k.BolumBaskani ? await bolumAcilislari.CountAsync(a => !a.Egitmenler.Any()) : 0,
            BekleyenRaporSayisi = k.BolumBaskani
                ? await db.Sinavlar.CountAsync(s => s.DersAcilis.Ders.BolumId == k.BolumId && s.RaporDurumu == RaporDurumu.Gonderildi)
                : 0,
            BekleyenSifreTalebi = await sifreSifirlama.YetkiliOlduguTalepler(k).CountAsync(t => t.Durum == OnayDurumu.Beklemede),
            OptikTaslakVar = k.Dekan && await db.OptikFormSablonlari.AnyAsync(s => s.OnayDurumu == OnayDurumu.Beklemede),
            BolognasizBolumSayisi = k.Dekan ? await yetki.YonetebildigiBolumler(k).CountAsync(b => b.BolognaAdresi == null) : 0,
            YapayZekaTanimli = k.BilgiIslem && await db.YapayZekaAyarlari.AnyAsync(a => a.SifreliApiAnahtari != null)
        });
    }
}
