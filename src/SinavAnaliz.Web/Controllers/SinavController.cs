using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services.Dosya;
using SinavAnaliz.Services.Sinavlar;
using SinavAnaliz.Services.Yetki;
using SinavAnaliz.Web.Altyapi;
using SinavAnaliz.Web.ViewModels;

namespace SinavAnaliz.Web.Controllers;

/// <summary>
/// Sınav girişi sihirbazı. Her adım GET ile gösterilir, POST ile kaydedilip bir sonraki adıma geçilir.
///   Çoktan seçmeli: Dosya → Anahtar → Eslestirme → Puanlar → Ciktilar
///   Açık uçlu    : Sorular → PuanGirisi → Ciktilar
/// Yazma işlemleri yalnızca dersin eğitmenine; Ozet sayfası dersi görebilen herkese açıktır.
/// </summary>
public class SinavController(
    AppDbContext db,
    YetkiServisi yetki,
    SinavServisi servis,
    AcikUcluServisi acikUclu,
    OgrenmeCiktisiServisi ciktilar,
    SinavAnaliz.Services.IslemKaydiServisi islemKaydi,
    SinavAnaliz.Services.YapayZeka.YapayZekaServisi yapayZeka,
    SinavAnaliz.Services.YapayZeka.KitapcikOnerici onerici) : Controller
{
    private const long EnBuyukBelgeBoyutu = 15 * 1024 * 1024;
    private const long EnBuyukDosyaBoyutu = 5 * 1024 * 1024;

    // ---------- Başlat / Sil / Devam ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Baslat(int acilisId, SinavTuru tur, SoruTipi tip)
    {
        if (!await yetki.DegistirebilirMiAsync(User, acilisId)) return Forbid();

        var (sonuc, sinavId) = await servis.OlusturAsync(acilisId, tur, tip, User.Id());
        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.Mesaj;
            return RedirectToAction("Detay", "Ders", new { id = acilisId });
        }
        return RedirectToAction(nameof(Devam), new { id = sinavId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var sinav = await db.Sinavlar.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (sinav == null) return NotFound();
        if (!await yetki.DegistirebilirMiAsync(User, sinav.DersAcilisId)) return Forbid();
        if (RaporKilitli(sinav))
        {
            TempData["Hata"] = "Raporu bölüm başkanlığına gönderilmiş sınav silinemez; önce raporu geri çekin.";
            return RedirectToAction("Sinav", "Analiz", new { id });
        }

        var sonuc = await servis.SilAsync(id, User.Id());
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction("Detay", "Ders", new { id = sinav.DersAcilisId });
    }

    /// <summary>Veri girilmemiş sınavı çoktan seçmeli ↔ açık uçlu arasında çevirir; yeni tipin ilk adımına gider.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TipDegistir(int id)
    {
        var sinav = await db.Sinavlar.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (sinav == null) return NotFound();
        if (!await yetki.DegistirebilirMiAsync(User, sinav.DersAcilisId)) return Forbid();

        var sonuc = await servis.TipDegistirAsync(id, User.Id());
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Devam), new { id });
    }

    /// <summary>Sınava kaldığı yerden devam: ulaşılabilen en ileri adıma, sınav tamamsa özete gider.</summary>
    public async Task<IActionResult> Devam(int id)
    {
        var sinav = await db.Sinavlar.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (sinav == null) return NotFound();
        if (sinav.Durum == SinavDurumu.Tamamlandi) return RedirectToAction(nameof(Ozet), new { id });

        var adim = SinavBasligiVM.AdimlariGetir(sinav.SoruTipi).Last(a => sinav.Durum >= a.GerekenDurum);
        return RedirectToAction(adim.Eylem, new { id });
    }

    // ---------- Çoktan seçmeli 1) Optik dosyası ----------

    [HttpGet]
    public async Task<IActionResult> Dosya(int id)
    {
        var (sinav, engel) = await YazmaIcinYukleAsync(id, nameof(Dosya));
        if (engel != null) return engel;

        var yururlukteki = await db.OptikFormSablonlari.Where(s => s.Yururlukte).Select(s => s.Ad).FirstOrDefaultAsync();
        return View(new DosyaAdimiVM
        {
            Baslik = Baslik(sinav!, nameof(Dosya)),
            Okuma = await servis.OptikOkuAsync(sinav!),
            // Yeni dosya her zaman yürürlükteki formatla okunur (SinavServisi); eski dosyanın formatı ayrıca gösterilir.
            SablonAdi = yururlukteki,
            YukluSablonAdi = sinav!.OptikFormSablonu?.Ad is { } yuklu && yuklu != yururlukteki ? yuklu : null,
            SonucVar = await db.SinavSonuclari.AnyAsync(s => s.SinavId == id)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(EnBuyukDosyaBoyutu)]
    public async Task<IActionResult> Dosya(int id, IFormFile? dosya)
    {
        var (_, engel) = await YazmaIcinYukleAsync(id, nameof(Dosya));
        if (engel != null) return engel;

        if (dosya == null || dosya.Length == 0)
        {
            TempData["Hata"] = "Optik okuyucudan çıkan .txt dosyasını seçin.";
            return RedirectToAction(nameof(Dosya), new { id });
        }

        using var bellek = new MemoryStream();
        await dosya.CopyToAsync(bellek);
        var (sonuc, okuma) = await servis.OptikYukleAsync(id, bellek.ToArray(), User.Id());

        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        if (okuma?.Uyarilar.Count > 0) TempData["Uyarilar"] = string.Join("\n", okuma.Uyarilar.Take(20));
        return RedirectToAction(sonuc.Basarili ? nameof(Anahtar) : nameof(Dosya), new { id });
    }

    // ---------- Çoktan seçmeli 2) Cevap anahtarı ----------

    [HttpGet]
    public async Task<IActionResult> Anahtar(int id)
    {
        var (sinav, engel) = await YazmaIcinYukleAsync(id, nameof(Anahtar));
        if (engel != null) return engel;
        return View(await AnahtarModeliAsync(sinav!));
    }

    /// <summary>Kayıtlı anahtar, yoksa optikteki anahtar satırları, yoksa boş form; yüklenen kitapçık belgeleriyle birlikte.</summary>
    private async Task<AnahtarAdimiVM> AnahtarModeliAsync(Sinav sinav)
    {
        var id = sinav.Id;
        var okuma = await servis.OptikOkuAsync(sinav);
        var optiktekiler = OptiktekiAnahtarlar(okuma!);

        var model = new AnahtarAdimiVM { Baslik = Baslik(sinav, nameof(Anahtar)), OptiktekiAnahtarlar = optiktekiler };
        await BelgeleriDoldurAsync(model);
        var kayitli = await db.CevapAnahtarlari.AsNoTracking().Where(a => a.SinavId == id).OrderBy(a => a.Kitapcik).ToListAsync();

        if (kayitli.Count > 0)
        {
            model.Kaynak = sinav!.AnahtarKaynagi ?? "Elle giriş";
            if (sinav.AnahtarOnayTarihi is { } onay)
                model.OnayBilgisi = $"{await db.Users.Where(u => u.Id == sinav.AnahtarOnaylayanId).Select(u => u.AdSoyad).FirstOrDefaultAsync()} · {onay:dd.MM.yyyy HH:mm}";
            model.SoruSayisi = sinav!.SoruSayisi;
            model.IptalSorular = string.Join(", ", await db.Sorular.Where(s => s.SinavId == id && s.Iptal).OrderBy(s => s.No).Select(s => s.No).ToListAsync());
            model.Kitapciklar = kayitli.Select(a => new KitapcikGirdisi
            {
                Kitapcik = a.Kitapcik, Cevaplar = a.Cevaplar, CokluDogrular = a.CokluDogrular,
                // Kayıtta boş sıralama "A ile aynı sıra" demektir; ekranda açıkça gösterilir (boş = seçilmedi).
                Siralama = a.SoruSiralamasi ?? (a.Kitapcik == "A" ? null : string.Join(",", Enumerable.Range(1, sinav.SoruSayisi))),
                SikSiralamasi = a.SikSiralamasi
            }).ToList();
        }
        else if (optiktekiler.Count > 0)
        {
            // Hoca cevap anahtarını optik forma işaretlemiş: otomatik getir.
            model.OptiktenDolduruldu = true;
            model.Kaynak = "Optik anahtar satırı";
            model.SoruSayisi = optiktekiler.Values.Max(c => c.Length);
            model.Kitapciklar = optiktekiler.Select(x => new KitapcikGirdisi { Kitapcik = x.Key, Cevaplar = x.Value }).ToList();
        }
        else
        {
            // Anahtar satırı yok: soru sayısını en uzun cevap dizisinden öner, kitapçıkları öğrenci satırlarından bul.
            model.SoruSayisi = Math.Max(1, okuma!.EnUzunCevap);
            var okunanKitapciklar = okuma.Ogrenciler.Select(o => o.Kitapcik).Where(k => k is "A" or "B" or "C" or "D").Distinct().OrderBy(k => k).ToList();
            model.Kitapciklar = (okunanKitapciklar.Count > 0 ? okunanKitapciklar : ["A"])
                .Select(k => new KitapcikGirdisi { Kitapcik = k! }).ToList();
        }

        if (model.Kitapciklar.All(k => k.Kitapcik != "A"))
            model.Kitapciklar.Insert(0, new KitapcikGirdisi { Kitapcik = "A" });
        return model;
    }

    private Task<List<KitapcikBelgesiVM>> BelgelerAsync(int sinavId) =>
        db.SoruKitapciklari.AsNoTracking().Where(b => b.SinavId == sinavId).OrderBy(b => b.Kitapcik)
            .Select(b => new KitapcikBelgesiVM(b.Kitapcik, b.DosyaAdi, b.YuklemeTarihi, b.Icerik.Length)).ToListAsync();

    private async Task BelgeleriDoldurAsync(AnahtarAdimiVM model)
    {
        model.Belgeler = await BelgelerAsync(model.Baslik.SinavId);
        model.YapayZekaHazir = await yapayZeka.HazirMiAsync();
    }

    // ---------- Soru kitapçığı belgeleri ve yapay zekâ önerisi ----------

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(EnBuyukBelgeBoyutu + 1024 * 1024)]
    public async Task<IActionResult> KitapcikYukle(int id, string? kitapcik, IFormFile? dosya)
    {
        var adim = await KitapcikAdimiAsync(id);
        var (_, engel) = await YazmaIcinYukleAsync(id, adim);
        if (engel != null) return engel;
        kitapcik = kitapcik?.Trim().ToUpperInvariant();
        var tur = dosya == null ? null : BelgeMetni.Tur(dosya.FileName);
        string? hata = kitapcik is not ("A" or "B" or "C" or "D") ? "Kitapçık seçin."
            : dosya == null || dosya.Length == 0 ? "Belge seçin."
            : dosya.Length > EnBuyukBelgeBoyutu ? "Belge en fazla 15 MB olabilir."
            : tur == null ? "Yalnızca PDF, Word (.docx) ya da taranmış görsel (JPG/PNG) yüklenebilir. Eski .doc dosyasını Word'de .docx olarak kaydedin."
            : null;
        if (hata != null) { TempData["Hata"] = hata; return RedirectToAction(adim, new { id }); }

        using var bellek = new MemoryStream();
        await dosya!.CopyToAsync(bellek);
        var icerik = bellek.ToArray();
        var belge = await db.SoruKitapciklari.FirstOrDefaultAsync(b => b.SinavId == id && b.Kitapcik == kitapcik);
        if (belge == null) db.SoruKitapciklari.Add(belge = new SoruKitapcigi { SinavId = id, Kitapcik = kitapcik! });
        belge.DosyaAdi = Path.GetFileName(dosya.FileName);
        belge.IcerikTuru = tur!;
        belge.Icerik = icerik;
        belge.Metin = BelgeMetni.Cikar(icerik, tur!);
        belge.YuklemeTarihi = DateTime.Now;
        belge.YukleyenId = User.Id();
        islemKaydi.Ekle(User.Id(), "Soru kitapçığı yüklendi", $"Sınav #{id}: {kitapcik} kitapçığı, {belge.DosyaAdi}");
        await db.SaveChangesAsync();
        TempData["Basari"] = $"{kitapcik} kitapçığı yüklendi." + (string.IsNullOrWhiteSpace(belge.Metin) && tur == BelgeMetni.Docx ? " Belgeden metin okunamadı." : "");
        return RedirectToAction(adim, new { id });
    }

    /// <summary>Kitapçık belgesi çoktan seçmelide cevap anahtarı, açık uçluda sorular adımında yönetilir.</summary>
    private async Task<string> KitapcikAdimiAsync(int id) =>
        await db.Sinavlar.Where(s => s.Id == id).Select(s => s.SoruTipi).FirstOrDefaultAsync() == SoruTipi.AcikUclu ? nameof(Sorular) : nameof(Anahtar);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> KitapcikSil(int id, string kitapcik)
    {
        var adim = await KitapcikAdimiAsync(id);
        var (_, engel) = await YazmaIcinYukleAsync(id, adim);
        if (engel != null) return engel;
        var belge = await db.SoruKitapciklari.FirstOrDefaultAsync(b => b.SinavId == id && b.Kitapcik == kitapcik);
        if (belge != null)
        {
            db.SoruKitapciklari.Remove(belge);
            islemKaydi.Ekle(User.Id(), "Soru kitapçığı silindi", $"Sınav #{id}: {kitapcik} kitapçığı, {belge.DosyaAdi}");
            await db.SaveChangesAsync();
        }
        return RedirectToAction(adim, new { id });
    }

    /// <summary>Yüklenen belgeyi görüntüler (dersi görebilen herkes).</summary>
    [HttpGet]
    public async Task<IActionResult> Kitapcik(int id, string kitapcik)
    {
        var acilisId = await db.Sinavlar.Where(s => s.Id == id).Select(s => (int?)s.DersAcilisId).FirstOrDefaultAsync();
        if (acilisId == null) return NotFound();
        if (!await yetki.EgitmenMiAsync(User, acilisId.Value) && !await yetki.RaporuGorebilirMiAsync(User, id)) return Forbid();
        var b = await db.SoruKitapciklari.AsNoTracking().FirstOrDefaultAsync(x => x.SinavId == id && x.Kitapcik == kitapcik);
        if (b == null) return NotFound();
        // PDF ve görsel tarayıcıda açılsın (indirme yerine); Word belgesi zaten indirilir.
        Response.Headers.ContentDisposition = $"inline; filename*=UTF-8''{Uri.EscapeDataString(b.DosyaAdi)}";
        return File(b.Icerik, b.IcerikTuru);
    }

    /// <summary>
    /// Yapay zekâ önerisi: A kitapçığından cevap anahtarı ve soru metinleri, diğer kitapçıklardan soru ve şık eşlemesi.
    /// Hiçbir şey kaydedilmez; öneri forma doldurulur ve öğretim elemanı kontrol edip kaydedince geçerli olur.
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> YapayZekaOner(int id)
    {
        var (sinav, engel) = await YazmaIcinYukleAsync(id, nameof(Anahtar));
        if (engel != null) return engel;
        var belgeler = await db.SoruKitapciklari.AsNoTracking().Where(b => b.SinavId == id).OrderBy(b => b.Kitapcik).ToListAsync();
        var a = belgeler.FirstOrDefault(b => b.Kitapcik == "A");
        if (a == null) { TempData["Hata"] = "Önce A kitapçığının belgesini yükleyin."; return RedirectToAction(nameof(Anahtar), new { id }); }

        var (anahtar, hata) = await onerici.AnahtarAsync(a, HttpContext.RequestAborted);
        if (anahtar == null) { TempData["Hata"] = hata; return RedirectToAction(nameof(Anahtar), new { id }); }

        var model = await AnahtarModeliAsync(sinav!);
        model.YapayZekaOnerisi = true;
        model.OptiktenDolduruldu = false;
        model.Kaynak = "Yapay zekâ önerisi";
        model.SoruSayisi = anahtar.Cevaplar.Length;
        model.SoruMetinleri = anahtar.SoruMetinleri;
        model.YapayZekaNotlari = anahtar.Notlar;
        var kitapciklar = new List<KitapcikGirdisi> { new() { Kitapcik = "A", Cevaplar = anahtar.Cevaplar, CokluDogrular = model.Kitapciklar.FirstOrDefault(k => k.Kitapcik == "A")?.CokluDogrular } };
        foreach (var x in belgeler.Where(b => b.Kitapcik != "A"))
        {
            var (esleme, eslemeHatasi) = await onerici.EslemeAsync(a, x, anahtar.Cevaplar, HttpContext.RequestAborted);
            if (esleme == null)
            {
                model.YapayZekaNotlari.Add(eslemeHatasi!);
                kitapciklar.Add(model.Kitapciklar.FirstOrDefault(k => k.Kitapcik == x.Kitapcik) ?? new KitapcikGirdisi { Kitapcik = x.Kitapcik });
                continue;
            }
            model.YapayZekaNotlari.AddRange(esleme.Notlar);
            kitapciklar.Add(new KitapcikGirdisi
            {
                Kitapcik = x.Kitapcik, Cevaplar = esleme.Cevaplar,
                Siralama = string.Join(",", esleme.Siralama), SikSiralamasi = esleme.SikSiralamasi
            });
        }
        // Belgesi olmayan ama optikte / kayıtta bulunan kitapçıklar formda kalır.
        kitapciklar.AddRange(model.Kitapciklar.Where(k => kitapciklar.All(x => x.Kitapcik != k.Kitapcik)));
        model.Kitapciklar = kitapciklar.OrderBy(k => k.Kitapcik).ToList();
        islemKaydi.Ekle(User.Id(), "Yapay zekâdan cevap anahtarı önerisi alındı", $"Sınav #{id}: {belgeler.Count} kitapçık");
        await db.SaveChangesAsync();
        return View(nameof(Anahtar), model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Anahtar(int id, AnahtarAdimiVM model)
    {
        var (sinav, engel) = await YazmaIcinYukleAsync(id, nameof(Anahtar));
        if (engel != null) return engel;

        var sonuc = await servis.CevapAnahtariKaydetAsync(id, new CevapAnahtariGirdisi
        {
            SoruSayisi = model.SoruSayisi,
            IptalSorular = model.IptalSorular,
            SoruMetinleri = model.SoruMetinleri,
            Kaynak = model.Kaynak,
            Onaylandi = model.Onaylandi,
            Kitapciklar = model.Kitapciklar.Where(k => !string.IsNullOrWhiteSpace(k.Kitapcik)).ToList()
        }, User.Id());

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError("", sonuc.Mesaj);
            model.Baslik = Baslik(sinav!, nameof(Anahtar));
            model.OptiktekiAnahtarlar = OptiktekiAnahtarlar((await servis.OptikOkuAsync(sinav!))!);
            await BelgeleriDoldurAsync(model);
            return View(model);
        }

        TempData["Basari"] = sonuc.Mesaj;
        var sonrakiDurum = await db.Sinavlar.Where(s => s.Id == id).Select(s => s.Durum).FirstAsync();
        return RedirectToAction(sonrakiDurum >= SinavDurumu.Puanlar ? nameof(Puanlar) : nameof(Eslestirme), new { id });
    }

    // ---------- Çoktan seçmeli 3) Eşleştirme ----------

    [HttpGet]
    public async Task<IActionResult> Eslestirme(int id)
    {
        var (sinav, engel) = await YazmaIcinYukleAsync(id, nameof(Eslestirme));
        if (engel != null) return engel;

        return View(new EslestirmeAdimiVM
        {
            Baslik = Baslik(sinav!, nameof(Eslestirme)),
            Sonuc = (await servis.EslestirmeHazirlaAsync(sinav!))!,
            Liste = await servis.ListeAsync(sinav!.DersAcilisId),
            Kitapciklar = await db.CevapAnahtarlari.Where(a => a.SinavId == id).OrderBy(a => a.Kitapcik).Select(a => a.Kitapcik).ToListAsync(),
            KayitliSecimler = await db.SinavSonuclari
                .Where(s => s.SinavId == id && s.OptikSatirNo != null)
                .ToDictionaryAsync(s => s.OptikSatirNo!.Value, s => s.OgrenciId)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Eslestirme(int id, List<EslestirmeSecimiVM> secim)
    {
        var (_, engel) = await YazmaIcinYukleAsync(id, nameof(Eslestirme));
        if (engel != null) return engel;

        var sonuc = await servis.EslestirmeKaydetAsync(id,
            secim.Select(s => new EslestirmeSecimi(s.SatirNo, s.OgrenciId, s.Kitapcik)).ToList(), User.Id());
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(sonuc.Basarili ? nameof(Puanlar) : nameof(Eslestirme), new { id });
    }

    // ---------- Çoktan seçmeli 4) Puanlar ----------

    [HttpGet]
    public async Task<IActionResult> Puanlar(int id)
    {
        var (sinav, engel) = await YazmaIcinYukleAsync(id, nameof(Puanlar));
        if (engel != null) return engel;
        return View(await PuanlarModeliAsync(sinav!, nameof(Puanlar), yazabilir: true));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Puanlar(int id, Dictionary<int, string?> duzeltme, string? gerekce)
    {
        var (_, engel) = await YazmaIcinYukleAsync(id, nameof(Puanlar));
        if (engel != null) return engel;

        var degerler = new Dictionary<int, decimal?>();
        foreach (var (sonucId, metin) in duzeltme)
        {
            if (!PuanCoz(metin, out var d))
            {
                TempData["Hata"] = $"\"{metin}\" geçerli bir puan değil.";
                return RedirectToAction(nameof(Puanlar), new { id });
            }
            degerler[sonucId] = d;
        }

        var sonuc = await servis.PuanDuzeltmeleriKaydetAsync(id, degerler, User.Id(), gerekce);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(sonuc.Basarili ? nameof(Ciktilar) : nameof(Puanlar), new { id });
    }

    // ---------- Açık uçlu 1) Sorular ----------

    [HttpGet]
    public async Task<IActionResult> Sorular(int id)
    {
        var (sinav, engel) = await YazmaIcinYukleAsync(id, nameof(Sorular));
        if (engel != null) return engel;

        var puanlar = await db.Sorular.Where(s => s.SinavId == id).OrderBy(s => s.No).Select(s => s.MaxPuan).ToListAsync();
        return View(new SorularAdimiVM
        {
            Baslik = Baslik(sinav!, nameof(Sorular)),
            Puanlar = puanlar.Count > 0 ? puanlar : [20, 20, 20, 20, 20], // Yönerge: en az 5 soru, toplam 100
            PuanGirilmis = await db.SinavSonuclari.AnyAsync(s => s.SinavId == id),
            Belgeler = await BelgelerAsync(id)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sorular(int id, List<string?> puan)
    {
        var (sinav, engel) = await YazmaIcinYukleAsync(id, nameof(Sorular));
        if (engel != null) return engel;

        var degerler = new List<decimal>();
        foreach (var metin in puan)
        {
            if (!PuanCoz(metin, out var d) || d == null)
            {
                TempData["Hata"] = "Her sorunun puanını sayı olarak girin.";
                return RedirectToAction(nameof(Sorular), new { id });
            }
            degerler.Add(d.Value);
        }

        var sonuc = await acikUclu.SorulariKaydetAsync(id, degerler, User.Id());
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(sonuc.Basarili ? nameof(PuanGirisi) : nameof(Sorular), new { id });
    }

    // ---------- Açık uçlu 2) Puan girişi ----------

    [HttpGet]
    public async Task<IActionResult> PuanGirisi(int id)
    {
        var (sinav, engel) = await YazmaIcinYukleAsync(id, nameof(PuanGirisi));
        if (engel != null) return engel;
        return View(await PuanGirisiModeliAsync(sinav!));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> PuanGirisi(int id, List<PuanGirisFormVM> o, string? gerekce)
    {
        var (_, engel) = await YazmaIcinYukleAsync(id, nameof(PuanGirisi));
        if (engel != null) return engel;

        var girdiler = new List<OgrenciPuanGirdisi>();
        foreach (var satir in o)
        {
            var puanlar = new Dictionary<int, decimal?>();
            foreach (var (no, metin) in satir.P)
            {
                if (!PuanCoz(metin, out var d))
                {
                    TempData["Hata"] = $"{no}. soruda \"{metin}\" geçerli bir puan değil.";
                    return RedirectToAction(nameof(PuanGirisi), new { id });
                }
                puanlar[no] = d;
            }
            girdiler.Add(new OgrenciPuanGirdisi(satir.OgrenciId, satir.Girmedi, puanlar));
        }

        var sonuc = await acikUclu.PuanlariKaydetAsync(id, girdiler, User.Id(), gerekce);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(sonuc.Basarili ? nameof(Ciktilar) : nameof(PuanGirisi), new { id });
    }

    /// <summary>Puan girişi için Excel şablonu (mevcut puanlar dolu gelir).</summary>
    [HttpGet]
    public async Task<IActionResult> PuanSablonu(int id)
    {
        var (sinav, engel) = await YazmaIcinYukleAsync(id, nameof(PuanGirisi));
        if (engel != null) return engel;

        var model = await PuanGirisiModeliAsync(sinav!);
        var baslik = $"{sinav!.DersAcilis.Ders.Kod} {sinav.DersAcilis.Ders.Ad} — {model.Baslik.TurAdi} puanları";
        var icerik = PuanExceli.SablonOlustur(baslik, model.Sorular,
            model.Satirlar.Select(s => new PuanExceliOgrencisi(s.Numara, s.AdSoyad, s.Girmedi, s.Puanlar)).ToList());
        return File(icerik, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"{sinav.DersAcilis.Ders.Kod}_{model.Baslik.TurAdi}_puanlar.xlsx");
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(EnBuyukDosyaBoyutu)]
    public async Task<IActionResult> PuanExceliYukle(int id, IFormFile? dosya, string? gerekce)
    {
        var (sinav, engel) = await YazmaIcinYukleAsync(id, nameof(PuanGirisi));
        if (engel != null) return engel;
        if (dosya == null || dosya.Length == 0)
        {
            TempData["Hata"] = "Doldurduğunuz Excel şablonunu seçin.";
            return RedirectToAction(nameof(PuanGirisi), new { id });
        }

        List<PuanExceliSatiri> satirlar;
        List<string> hatalar;
        await using (var akis = dosya.OpenReadStream())
            (satirlar, hatalar) = PuanExceli.Oku(akis);
        if (hatalar.Count > 0)
        {
            TempData["Hata"] = "Excel'de düzeltilmesi gereken hücreler var; hiçbir puan kaydedilmedi.";
            TempData["Uyarilar"] = string.Join("\n", hatalar.Take(20));
            return RedirectToAction(nameof(PuanGirisi), new { id });
        }

        var liste = (await servis.ListeAsync(sinav!.DersAcilisId)).ToDictionary(o => o.Numara);
        var bilinmeyen = satirlar.Where(s => !liste.ContainsKey(s.Numara)).Select(s => s.Numara).ToList();
        var girdiler = satirlar.Where(s => liste.ContainsKey(s.Numara))
            .Select(s => new OgrenciPuanGirdisi(liste[s.Numara].OgrenciId, s.Girmedi, s.Puanlar)).ToList();

        var sonuc = await acikUclu.PuanlariKaydetAsync(id, girdiler, User.Id(), gerekce);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        if (bilinmeyen.Count > 0)
            TempData["Uyarilar"] = $"Sınıf listesinde olmayan numaralar atlandı: {string.Join(", ", bilinmeyen.Take(20))}";
        return RedirectToAction(nameof(PuanGirisi), new { id });
    }

    // ---------- Son adım: soru – öğrenme çıktısı eşleştirmesi ----------

    [HttpGet]
    public async Task<IActionResult> Ciktilar(int id)
    {
        var (sinav, engel) = await YazmaIcinYukleAsync(id, nameof(Ciktilar));
        if (engel != null) return engel;
        return View(await CiktilarModeliAsync(sinav!));
    }

    private async Task<CiktilarAdimiVM> CiktilarModeliAsync(Sinav sinav)
    {
        var id = sinav.Id;
        // Kullanımdan kaldırılan çıktı yalnızca bu sınavda zaten eşleşmişse gösterilir (kaldırılabilsin diye).
        var ciktiListesi = await db.OgrenmeCiktilari.AsNoTracking()
            .Where(c => c.DersAcilisId == sinav!.DersAcilisId && (c.KaldirilmaTarihi == null || c.Eslesmeler.Any(e => e.Soru.SinavId == id)))
            .OrderBy(c => c.SiraNo)
            .Select(c => new CiktiSatiriVM { Id = c.Id, SiraNo = c.SiraNo, Aciklama = c.Aciklama, Kaldirildi = c.KaldirilmaTarihi != null })
            .ToListAsync();

        return new CiktilarAdimiVM
        {
            YapayZekaHazir = await yapayZeka.HazirMiAsync(),
            Baslik = Baslik(sinav!, nameof(Ciktilar)),
            Ciktilar = ciktiListesi,
            OncekiDonem = ciktiListesi.Count == 0 ? await ciktilar.OncekiDonemAsync(sinav!.DersAcilisId) : null,
            Sorular = await db.Sorular.AsNoTracking()
                .Where(s => s.SinavId == id).OrderBy(s => s.No)
                .Select(s => new CiktiSorusuVM
                {
                    No = s.No,
                    MaxPuan = s.MaxPuan,
                    Iptal = s.Iptal,
                    Metin = s.Metin,
                    SeciliCiktilar = s.Eslesmeler.Select(e => e.OgrenmeCiktisiId).ToHashSet()
                })
                .ToListAsync()
        };
    }

    /// <summary>Yapay zekâdan soru–öğrenme çıktısı eşleştirme önerisi: kutular işaretlenir, kaydetmek öğretim elemanına kalır.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CiktiOner(int id)
    {
        var (sinav, engel) = await YazmaIcinYukleAsync(id, nameof(Ciktilar));
        if (engel != null) return engel;
        var model = await CiktilarModeliAsync(sinav!);
        var a = await db.SoruKitapciklari.AsNoTracking().FirstOrDefaultAsync(b => b.SinavId == id && b.Kitapcik == "A");
        var (oneri, notlar, hata) = await onerici.CiktiEslemesiAsync(a,
            model.Sorular.Select(s => (s.No, s.Metin, s.Iptal)).ToList(),
            model.Ciktilar.Where(c => !c.Kaldirildi).Select(c => (c.Id, c.Kod, c.Aciklama)).ToList(), HttpContext.RequestAborted);
        if (oneri == null) { TempData["Hata"] = hata; return RedirectToAction(nameof(Ciktilar), new { id }); }

        foreach (var s in model.Sorular)
            s.SeciliCiktilar = oneri.TryGetValue(s.No, out var c) ? c.ToHashSet() : [];
        model.YapayZekaOnerisi = true;
        model.YapayZekaNotlari = notlar;
        islemKaydi.Ekle(User.Id(), "Yapay zekâdan öğrenme çıktısı eşleştirme önerisi alındı", $"Sınav #{id}");
        await db.SaveChangesAsync();
        return View(nameof(Ciktilar), model);
    }

    /// <param name="secim">"soruNo:ciktiId" biçiminde işaretli kutular.</param>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ciktilar(int id, List<string> secim)
    {
        var (_, engel) = await YazmaIcinYukleAsync(id, nameof(Ciktilar));
        if (engel != null) return engel;

        var eslesmeler = secim
            .Select(s => s.Split(':'))
            .Where(p => p.Length == 2 && int.TryParse(p[0], out _) && int.TryParse(p[1], out _))
            .GroupBy(p => int.Parse(p[0]), p => int.Parse(p[1]))
            .ToDictionary(g => g.Key, g => (IReadOnlyCollection<int>)g.ToList());

        var sonuc = await ciktilar.SoruEslesmeleriniKaydetAsync(id, eslesmeler, User.Id());
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(sonuc.Basarili ? nameof(Ozet) : nameof(Ciktilar), new { id });
    }

    // ---------- Özet (salt okunur; bölüm başkanı ve dekan da görür) ----------

    public async Task<IActionResult> Ozet(int id)
    {
        var sinav = await SinavBasligiIcinYukleAsync(id);
        if (sinav == null) return NotFound();
        if (!await yetki.RaporuGorebilirMiAsync(User, sinav.Id)) return Forbid();
        if (!SinavServisi.SonuclarHazir(sinav)) return RedirectToAction(nameof(Devam), new { id });

        return View(await PuanlarModeliAsync(sinav, "", await yetki.DegistirebilirMiAsync(User, sinav.DersAcilisId)));
    }

    /// <summary>OBİS'e yüklenecek sınav notu dosyası (OGRENCINO | ADSOYAD | SINAVNOTU).</summary>
    public async Task<IActionResult> ObisDosyasi(int id)
    {
        var sinav = await SinavBasligiIcinYukleAsync(id);
        if (sinav == null) return NotFound();
        if (!await yetki.EgitmenMiAsync(User, sinav.DersAcilisId)) return Forbid();
        if (!SinavServisi.SonuclarHazir(sinav)) return RedirectToAction(nameof(Devam), new { id });

        var satirlar = await db.SinavSonuclari.AsNoTracking()
            .Where(s => s.SinavId == id)
            .OrderBy(s => s.Ogrenci.Numara)
            .Select(s => new ObisNotSatiri(s.Ogrenci.Numara, s.Ogrenci.AdSoyad,
                s.Girmedi ? null : s.DuzeltilmisPuan ?? s.HesaplananPuan))
            .ToListAsync();

        return File(ObisNotDosyasi.Olustur(satirlar),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"{sinav.DersAcilis.Ders.Kod}_{SinavServisi.TurAdi(sinav.Tur)}_OBIS.xlsx");
    }

    // ---------- Yardımcılar ----------

    private Task<Sinav?> SinavBasligiIcinYukleAsync(int id) =>
        db.Sinavlar.AsNoTracking()
            .Include(s => s.DersAcilis).ThenInclude(a => a.Ders)
            .Include(s => s.OptikFormSablonu)
            .FirstOrDefaultAsync(s => s.Id == id);

    /// <summary>
    /// Sınavı yükler. Kullanıcı eğitmen değilse, adım bu sınav tipine ait değilse veya adıma henüz
    /// gelinmediyse engelleyen sonucu döner.
    /// </summary>
    private async Task<(Sinav? Sinav, IActionResult? Engel)> YazmaIcinYukleAsync(int id, string eylem)
    {
        var sinav = await SinavBasligiIcinYukleAsync(id);
        if (sinav == null) return (null, NotFound());
        if (!await yetki.DegistirebilirMiAsync(User, sinav.DersAcilisId))
        {
            if (!await yetki.EgitmenMiAsync(User, sinav.DersAcilisId)) return (null, Forbid());
            TempData["Hata"] = "Ders kesinleştirildiği ya da geçmiş döneme ait olduğu için sınav değiştirilemez.";
            return (null, RedirectToAction("Detay", "Ders", new { id = sinav.DersAcilisId }));
        }
        // Bölüm başkanlığına gönderilmiş raporun verisi değişmez: başkanın gördüğü rapor sessizce değişmesin.
        if (RaporKilitli(sinav))
        {
            TempData["Hata"] = "Bu sınavın raporu bölüm başkanlığına gönderildi; değiştirmek için önce raporu geri çekin.";
            return (null, RedirectToAction("Sinav", "Analiz", new { id }));
        }

        var adim = SinavBasligiVM.AdimlariGetir(sinav.SoruTipi).FirstOrDefault(a => a.Eylem == eylem);
        if (adim == null) return (null, RedirectToAction(nameof(Devam), new { id }));
        if (sinav.Durum < adim.GerekenDurum)
        {
            TempData["Hata"] = "Önce önceki adımı tamamlayın.";
            return (null, RedirectToAction(nameof(Devam), new { id }));
        }
        return (sinav, null);
    }

    private static bool RaporKilitli(Sinav s) => s.RaporDurumu is RaporDurumu.Gonderildi or RaporDurumu.Incelendi;

    private static SinavBasligiVM Baslik(Sinav s, string eylem) => new()
    {
        SinavId = s.Id,
        AcilisId = s.DersAcilisId,
        DersKodu = s.DersAcilis.Ders.Kod,
        DersAdi = s.DersAcilis.Ders.Ad,
        Tur = s.Tur,
        SoruTipi = s.SoruTipi,
        Durum = s.Durum,
        AktifEylem = eylem,
        TipDegistirilebilir = SinavServisi.TipDegistirilebilir(s)
    };

    private static Dictionary<string, string> OptiktekiAnahtarlar(OptikOkumaSonucu okuma) =>
        okuma.CevapAnahtarlari
            .GroupBy(a => a.Kitapcik ?? "A").OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.First().Cevaplar.Replace(" ", ""));

    /// <summary>"12,5" veya "12.5" → 12.5; boş → null. Form tarayıcıdan kültürden bağımsız alınır.</summary>
    private static bool PuanCoz(string? metin, out decimal? deger)
    {
        deger = null;
        if (string.IsNullOrWhiteSpace(metin)) return true;
        if (!decimal.TryParse(metin.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var d)) return false;
        deger = Math.Round(d, 2);
        return true;
    }

    private async Task<PuanGirisiVM> PuanGirisiModeliAsync(Sinav sinav)
    {
        var sorular = await db.Sorular.AsNoTracking().Where(s => s.SinavId == sinav.Id).OrderBy(s => s.No)
            .Select(s => new { s.Id, s.No, s.MaxPuan }).ToListAsync();
        var sonuclar = await db.SinavSonuclari.AsNoTracking().Where(s => s.SinavId == sinav.Id)
            .Select(s => new { s.OgrenciId, s.Girmedi, Puanlar = s.SoruPuanlari.Select(p => new { p.Soru.No, p.Puan }).ToList() })
            .ToDictionaryAsync(s => s.OgrenciId);

        return new PuanGirisiVM
        {
            Baslik = Baslik(sinav, nameof(PuanGirisi)),
            Sorular = sorular.Select(s => (s.No, s.MaxPuan)).ToList(),
            Satirlar = (await servis.ListeAsync(sinav.DersAcilisId)).Select(o =>
            {
                sonuclar.TryGetValue(o.OgrenciId, out var r);
                return new PuanGirisSatiriVM
                {
                    OgrenciId = o.OgrenciId,
                    Numara = o.Numara,
                    AdSoyad = o.AdSoyad,
                    Girmedi = r?.Girmedi ?? false,
                    Puanlar = r?.Puanlar.ToDictionary(p => p.No, p => (decimal?)p.Puan) ?? []
                };
            }).ToList()
        };
    }

    private async Task<PuanlarVM> PuanlarModeliAsync(Sinav sinav, string eylem, bool yazabilir)
    {
        var satirlar = await db.SinavSonuclari.AsNoTracking()
            .Where(s => s.SinavId == sinav.Id)
            .OrderBy(s => s.Girmedi).ThenBy(s => s.Ogrenci.Numara)
            .Select(s => new PuanSatiriVM
            {
                SonucId = s.Id,
                Numara = s.Ogrenci.Numara,
                AdSoyad = s.Ogrenci.AdSoyad,
                Kitapcik = s.Kitapcik,
                Girmedi = s.Girmedi,
                Hesaplanan = s.HesaplananPuan,
                Duzeltilmis = s.DuzeltilmisPuan,
                Dogru = s.SoruPuanlari.Count(p => p.Puan > 0),
                Bos = s.SoruPuanlari.Count(p => p.Puan == 0 && (p.Cevap == null || !"ABCDE".Contains(p.Cevap))),
                Yanlis = s.SoruPuanlari.Count(p => p.Puan == 0 && p.Cevap != null && "ABCDE".Contains(p.Cevap))
            })
            .ToListAsync();

        return new PuanlarVM
        {
            Baslik = Baslik(sinav, eylem),
            Satirlar = satirlar,
            SoruSayisi = sinav.SoruSayisi,
            SoruPuani = sinav.SoruSayisi > 0 ? sinav.ToplamPuan / sinav.SoruSayisi : 0,
            Yazabilir = yazabilir,
            Degisiklikler = await db.NotDegisiklikleri.AsNoTracking()
                .Where(d => d.SinavId == sinav.Id)
                .OrderByDescending(d => d.Tarih)
                .Select(d => new NotDegisikligiSatiri(d.Tarih, d.Ogrenci.Numara, d.Ogrenci.AdSoyad, d.EskiPuan, d.YeniPuan,
                    d.Ayrinti, d.Gerekce, d.Kullanici.AdSoyad))
                .ToListAsync()
        };
    }
}
