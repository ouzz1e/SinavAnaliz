using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services;
using SinavAnaliz.Services.Analiz;
using SinavAnaliz.Services.Dosya;
using SinavAnaliz.Services.YapayZeka;
using SinavAnaliz.Services.Yetki;
using SinavAnaliz.Web.Altyapi;
using SinavAnaliz.Web.ViewModels;

namespace SinavAnaliz.Web.Controllers;

/// <summary>
/// Sınav analiz raporu: genel değerlendirme (yapay zekâ ya da kural tabanlı taslak + öğretim elemanının düzenlemesi),
/// "Bölüm Başkanlığına Gönder", bölüm başkanının incelemesi ve yazdırılabilir / indirilebilir rapor.
/// </summary>
public class RaporController(AppDbContext db, YetkiServisi yetki, RaporServisi rapor, AnalizServisi analiz, YapayZekaServisi yapayZeka) : Controller
{
    // ---------- Öğretim elemanı ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Gonder(int id)
    {
        if (!await EgitmenAsync(id)) return Forbid();
        return Don(await rapor.GonderAsync(id, User.Id()), id);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GeriCek(int id)
    {
        if (!await EgitmenAsync(id)) return Forbid();
        return Don(await rapor.GeriCekAsync(id, User.Id()), id);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GenelDegerlendirme(int id, string? metin)
    {
        if (!await EgitmenAsync(id)) return Forbid();
        return Don(await rapor.GenelDegerlendirmeKaydetAsync(id, metin, false, User.Id()), id);
    }

    /// <summary>Genel değerlendirme taslağı üretir (yapay zekâ ya da yapay zekâsız kural tabanlı). Mevcut metni ezmeden önce sorar (view'da).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Taslak(int id, bool yapayZekaIle)
    {
        if (!await EgitmenAsync(id)) return Forbid();
        var s = await db.Sinavlar.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new { x.Tur, x.DersAcilis.Ders.Kod, x.DersAcilis.Ders.Ad }).FirstAsync();
        var a = await analiz.SinavAnaliziAsync(id);
        if (a == null) return Don(IslemSonucu.Hata("Önce sınavın puanlarını girin."), id);

        string metin;
        if (yapayZekaIle)
        {
            var (uretilen, hata) = await yapayZeka.UretAsync(new YapayZekaIstegi(GenelDegerlendirmeTaslagi.Sistem,
                GenelDegerlendirmeTaslagi.Istem(a, $"{s.Kod} {s.Ad}", s.Tur.ToString())), HttpContext.RequestAborted);
            if (uretilen == null) return Don(IslemSonucu.Hata(hata!), id);
            metin = uretilen.Replace("**", "").Replace("##", "").Trim();
        }
        else metin = GenelDegerlendirmeTaslagi.KuralTabanli(a);

        var sonuc = await rapor.GenelDegerlendirmeKaydetAsync(id, metin, yapayZekaIle, User.Id());
        return Don(sonuc.Basarili
            ? IslemSonucu.Tamam(yapayZekaIle ? "Yapay zekâ taslağı hazır. Okuyup düzenledikten sonra kaydedin; son metin sizindir." : "Taslak hazır. Düzenleyip kaydedin.")
            : sonuc, id);
    }

    // ---------- Bölüm başkanlığı ----------

    [Authorize(Roles = Roller.BolumBaskani)]
    public async Task<IActionResult> Gelenler(RaporDurumu? durum)
    {
        var k = await yetki.YonetimKapsamiAsync(User);
        var q = db.Sinavlar.AsNoTracking().Where(s => s.DersAcilis.Ders.BolumId == k.BolumId && s.RaporDurumu != RaporDurumu.Taslak);
        if (durum != null) q = q.Where(s => s.RaporDurumu == durum);
        var satirlar = await q.OrderBy(s => s.RaporDurumu != RaporDurumu.Gonderildi).ThenByDescending(s => s.RaporGonderimTarihi)
            .Select(s => new GelenRaporVM
            {
                SinavId = s.Id, AcilisId = s.DersAcilisId, Kod = s.DersAcilis.Ders.Kod, Ad = s.DersAcilis.Ders.Ad,
                Donem = s.DersAcilis.Donem.AkademikYil + " " + (s.DersAcilis.Donem.Yariyil == Yariyil.Guz ? "Güz" : "Bahar"),
                Tur = s.Tur, Durum = s.RaporDurumu, GonderimTarihi = s.RaporGonderimTarihi,
                Gonderen = s.RaporGonderen != null ? s.RaporGonderen.AdSoyad : null, Not = s.RaporBaskanNotu
            }).ToListAsync();
        ViewBag.Durum = durum;
        return View(satirlar);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.BolumBaskani)]
    public async Task<IActionResult> Karar(int id, bool revizyon, string? not)
    {
        if (!await yetki.RaporuInceleyebilirMiAsync(User, id)) return Forbid();
        var sonuc = await rapor.KararAsync(id, revizyon, not, User.Id());
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction("Sinav", "Analiz", new { id });
    }

    // ---------- Yazdırılabilir rapor ----------

    /// <summary>
    /// Raporun tamamı: istatistikler, genel değerlendirme, soru ve çıktı analizi, öğretim elemanının seçtiği sayıda yüksek /
    /// orta / düşük başarılı örnek kâğıt. Tarayıcıdan PDF olarak kaydedilir.
    /// </summary>
    public async Task<IActionResult> Yazdir(int id, int ust = 3, int orta = 3, int alt = 3)
    {
        if (!await yetki.RaporuGorebilirMiAsync(User, id)) return Forbid();
        var model = await RaporModeliAsync(id, ust, orta, alt);
        return model == null ? NotFound() : View(model);
    }

    /// <summary>Seçilen örnek kâğıtların Excel dökümü (cevaplar, puanlar, doğru/yanlış/boş).</summary>
    public async Task<IActionResult> OrnekKagitlarExcel(int id, int ust = 3, int orta = 3, int alt = 3)
    {
        if (!await yetki.RaporuGorebilirMiAsync(User, id)) return Forbid();
        var b = await db.Sinavlar.AsNoTracking().Where(s => s.Id == id).Select(s => new { s.DersAcilis.Ders.Kod, s.Tur }).FirstAsync();
        var baslik = $"{b.Kod}-{b.Tur.GetDisplayName()}";
        var gruplar = await rapor.OrnekKagitlarAsync(id, Sinirla(ust), Sinirla(orta), Sinirla(alt));
        return File(OrnekKagitExceli.Olustur(gruplar), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{baslik}-ornek-kagitlar.xlsx");
    }

    private async Task<RaporVM?> RaporModeliAsync(int id, int ust, int orta, int alt)
    {
        var s = await db.Sinavlar.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new RaporVM
            {
                SinavId = x.Id, AcilisId = x.DersAcilisId, DersKodu = x.DersAcilis.Ders.Kod, DersAdi = x.DersAcilis.Ders.Ad,
                Donem = x.DersAcilis.Donem.AkademikYil + " " + (x.DersAcilis.Donem.Yariyil == Yariyil.Guz ? "Güz" : "Bahar"),
                Tur = x.Tur, SoruTipi = x.SoruTipi, RaporDurumu = x.RaporDurumu, GonderimTarihi = x.RaporGonderimTarihi,
                GenelDegerlendirme = x.GenelDegerlendirme, YapayZeka = x.GenelDegerlendirmeYapayZeka, BaskanNotu = x.RaporBaskanNotu,
                AnahtarKaynagi = x.AnahtarKaynagi, AnahtarOnaylayan = x.AnahtarOnaylayan != null ? x.AnahtarOnaylayan.AdSoyad : null, AnahtarOnayTarihi = x.AnahtarOnayTarihi,
                Egitmenler = x.DersAcilis.Egitmenler.OrderBy(e => e.Yardimci).Select(e => (e.Kullanici.Unvan != null ? e.Kullanici.Unvan + " " : "") + e.Kullanici.AdSoyad + (e.Yardimci ? " (yardımcı)" : "")).ToList()
            }).FirstOrDefaultAsync();
        if (s == null) return null;
        var a = await analiz.SinavAnaliziAsync(id);
        if (a == null) return null;
        s.Analiz = a;
        (s.Ust, s.Orta, s.Alt) = (Sinirla(ust), Sinirla(orta), Sinirla(alt));
        s.OrnekKagitlar = await rapor.OrnekKagitlarAsync(id, s.Ust, s.Orta, s.Alt);
        return s;
    }

    private static int Sinirla(int n) => Math.Clamp(n, 0, 50);

    /// <summary>Raporu düzenleyip gönderebilir mi? Dersin (yardımcı dahil) öğretim elemanı, ders kilitli/arşiv değilse.</summary>
    private async Task<bool> EgitmenAsync(int sinavId)
    {
        var acilisId = await db.Sinavlar.Where(s => s.Id == sinavId).Select(s => (int?)s.DersAcilisId).FirstOrDefaultAsync();
        return acilisId != null && await yetki.DegistirebilirMiAsync(User, acilisId.Value);
    }

    private IActionResult Don(IslemSonucu sonuc, int sinavId)
    {
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return Redirect(Url.Action("Sinav", "Analiz", new { id = sinavId }) + "#rapor");
    }
}
