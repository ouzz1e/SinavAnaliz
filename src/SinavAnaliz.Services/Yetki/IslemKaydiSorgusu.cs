using System.Security.Claims;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain;
using SinavAnaliz.Domain.Entities;

namespace SinavAnaliz.Services.Yetki;

public record IslemKaydiSatiri(long Id, DateTime Tarih, string? Kullanici, string? Bolum, string Islem, string? Ders, string? Detay, string? Eski, string? Yeni);

public class IslemKaydiFiltresi
{
    public DateTime? Baslangic { get; set; }
    public DateTime? Bitis { get; set; }
    public string? Kullanici { get; set; }
    public string? Islem { get; set; }
    public string? Ders { get; set; }
}

/// <summary>
/// İşlem kayıtlarının görülebilirlik hiyerarşisi:
///  - Dekanlık: fakültesindeki bütün kullanıcıların ve derslerin kayıtları.
///  - Bölüm başkanlığı: bölümündeki kullanıcıların ve derslerin kayıtları.
///  - Öğretim elemanı: kendi işlemleri ve sorumlusu olduğu derslerde yardımcısının yaptığı işlemler.
///  - Bilgi işlem: ders dışı (hesap, kurum, ayar) kayıtlar.
/// </summary>
public class IslemKaydiSorgusu(AppDbContext db, YetkiServisi yetki)
{
    public async Task<IQueryable<IslemKaydi>> GorebildikleriAsync(ClaimsPrincipal k)
    {
        var kapsam = await yetki.YonetimKapsamiAsync(k);
        var id = kapsam.KullaniciId;
        var sorumluDersler = db.DersEgitmenleri.Where(e => e.KullaniciId == id && !e.Yardimci).Select(e => e.DersAcilisId);
        var yardimcilar = db.DersEgitmenleri.Where(e => e.Yardimci && sorumluDersler.Contains(e.DersAcilisId)).Select(e => e.KullaniciId);

        return db.IslemKayitlari.Where(x =>
            x.KullaniciId == id
            || (x.DersAcilisId != null && sorumluDersler.Contains(x.DersAcilisId.Value) && yardimcilar.Contains(x.KullaniciId!.Value))
            || (kapsam.Dekan && (db.Users.Any(u => u.Id == x.KullaniciId && u.Bolum!.FakulteId == kapsam.FakulteId)
                                 || db.DersAcilislari.Any(a => a.Id == x.DersAcilisId && a.Ders.Bolum.FakulteId == kapsam.FakulteId)))
            || (kapsam.BolumBaskani && (db.Users.Any(u => u.Id == x.KullaniciId && u.BolumId == kapsam.BolumId)
                                        || db.DersAcilislari.Any(a => a.Id == x.DersAcilisId && a.Ders.BolumId == kapsam.BolumId)))
            || (kapsam.BilgiIslem && x.DersAcilisId == null));
    }

    public async Task<List<IslemKaydiSatiri>> ListeleAsync(ClaimsPrincipal k, IslemKaydiFiltresi f, int enFazla = 500)
    {
        var q = await GorebildikleriAsync(k);
        if (f.Baslangic is { } b) q = q.Where(x => x.Tarih >= b.Date);
        if (f.Bitis is { } s) q = q.Where(x => x.Tarih < s.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(f.Islem)) q = q.Where(x => x.Islem == f.Islem);
        if (!string.IsNullOrWhiteSpace(f.Kullanici))
            q = q.Where(x => db.Users.Any(u => u.Id == x.KullaniciId && (u.AdSoyad.Contains(f.Kullanici) || u.Email!.Contains(f.Kullanici))));
        if (!string.IsNullOrWhiteSpace(f.Ders))
            q = q.Where(x => db.DersAcilislari.Any(a => a.Id == x.DersAcilisId && (a.Ders.Kod.Contains(f.Ders) || a.Ders.Ad.Contains(f.Ders))));

        return await q.OrderByDescending(x => x.Tarih).ThenByDescending(x => x.Id).Take(enFazla)
            .Select(x => new IslemKaydiSatiri(
                x.Id, x.Tarih,
                db.Users.Where(u => u.Id == x.KullaniciId).Select(u => u.AdSoyad).FirstOrDefault(),
                db.Users.Where(u => u.Id == x.KullaniciId).Select(u => u.Bolum!.Ad).FirstOrDefault(),
                x.Islem,
                db.DersAcilislari.Where(a => a.Id == x.DersAcilisId).Select(a => a.Ders.Kod + " · " + a.Donem.AkademikYil).FirstOrDefault(),
                x.Detay, x.EskiDeger, x.YeniDeger))
            .ToListAsync();
    }

    public async Task<List<string>> IslemTurleriAsync(ClaimsPrincipal k) =>
        await (await GorebildikleriAsync(k)).Select(x => x.Islem).Distinct().OrderBy(x => x).ToListAsync();

    public static byte[] Excel(IReadOnlyList<IslemKaydiSatiri> satirlar)
    {
        using var kitap = new XLWorkbook();
        var s = kitap.AddWorksheet("İşlem kayıtları");
        string[] basliklar = ["Tarih", "Kullanıcı", "Bölüm", "İşlem", "Ders", "Ayrıntı", "Eski değer", "Yeni değer"];
        for (var i = 0; i < basliklar.Length; i++) s.Cell(1, i + 1).Value = basliklar[i];
        s.Row(1).Style.Font.Bold = true;
        for (var r = 0; r < satirlar.Count; r++)
        {
            var x = satirlar[r];
            s.Cell(r + 2, 1).Value = x.Tarih;
            s.Cell(r + 2, 1).Style.DateFormat.Format = "dd.MM.yyyy HH:mm";
            s.Cell(r + 2, 2).Value = x.Kullanici;
            s.Cell(r + 2, 3).Value = x.Bolum;
            s.Cell(r + 2, 4).Value = x.Islem;
            s.Cell(r + 2, 5).Value = x.Ders;
            s.Cell(r + 2, 6).Value = x.Detay;
            s.Cell(r + 2, 7).Value = x.Eski;
            s.Cell(r + 2, 8).Value = x.Yeni;
        }
        s.Columns().AdjustToContents(1, 200, 8, 60);
        s.SheetView.FreezeRows(1);
        using var bellek = new MemoryStream();
        kitap.SaveAs(bellek);
        return bellek.ToArray();
    }
}
