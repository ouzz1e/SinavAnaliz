using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain;
using SinavAnaliz.Domain.Entities;

namespace SinavAnaliz.Services.Yonetim;

/// <summary>Ders kataloğu ve dersin bir dönemde açılması (eğitmen atama dahil).</summary>
public class DersServisi(AppDbContext db, IslemKaydiServisi islemKaydi)
{
    // ---------- Katalog ----------

    public async Task<IslemSonucu> DersKaydetAsync(int? id, int bolumId, string kod, string ad, int yapanId)
    {
        kod = DersKoduDuzenle(kod);
        ad = ad.Trim();
        if (kod.Length < 3) return IslemSonucu.Hata("Ders kodu en az 3 karakter olmalı.");
        if (ad.Length < 3) return IslemSonucu.Hata("Ders adı en az 3 karakter olmalı.");
        if (!await db.Bolumler.AnyAsync(b => b.Id == bolumId)) return IslemSonucu.Hata("Bölüm bulunamadı.");
        if (await db.Dersler.AnyAsync(d => d.BolumId == bolumId && d.Kod == kod && d.Id != id))
            return IslemSonucu.Hata($"{kod} kodlu ders bu bölümde zaten var.");

        if (id == null)
            db.Dersler.Add(new Ders { BolumId = bolumId, Kod = kod, Ad = ad });
        else
        {
            var ders = await db.Dersler.FindAsync(id);
            if (ders == null) return IslemSonucu.Hata("Ders bulunamadı.");
            ders.BolumId = bolumId;
            ders.Kod = kod;
            ders.Ad = ad;
        }

        islemKaydi.Ekle(yapanId, id == null ? "Ders eklendi" : "Ders güncellendi", $"{kod} {ad}");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam($"{kod} {(id == null ? "eklendi" : "güncellendi")}.");
    }

    public async Task<IslemSonucu> DersSilAsync(int id, int yapanId)
    {
        var ders = await db.Dersler.FindAsync(id);
        if (ders == null) return IslemSonucu.Hata("Ders bulunamadı.");
        if (await db.DersAcilislari.AnyAsync(a => a.DersId == id))
            return IslemSonucu.Hata("Herhangi bir dönemde açılmış ders silinemez (geçmiş sınavlar korunur).");

        db.Dersler.Remove(ders);
        islemKaydi.Ekle(yapanId, "Ders silindi", $"{ders.Kod} {ders.Ad}");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam("Ders silindi.");
    }

    /// <summary>"bmu 201" → "BMU201"</summary>
    public static string DersKoduDuzenle(string kod) =>
        new string(kod.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToUpper(new System.Globalization.CultureInfo("tr-TR"));

    // ---------- Dönemlik açılış ----------

    public async Task<IslemSonucu> AcilisEkleAsync(int dersId, int donemId, IReadOnlyCollection<int> egitmenIdleri, int yapanId)
    {
        if (!await db.Dersler.AnyAsync(d => d.Id == dersId)) return IslemSonucu.Hata("Ders bulunamadı.");
        if (!await db.Donemler.AnyAsync(d => d.Id == donemId)) return IslemSonucu.Hata("Dönem bulunamadı.");
        if (await db.DersAcilislari.AnyAsync(a => a.DersId == dersId && a.DonemId == donemId))
            return IslemSonucu.Hata("Bu ders bu dönemde zaten açılmış.");

        var hata = await EgitmenleriDogrulaAsync(egitmenIdleri);
        if (hata != null) return IslemSonucu.Hata(hata);

        var acilis = new DersAcilis { DersId = dersId, DonemId = donemId };
        foreach (var id in egitmenIdleri.Distinct())
            acilis.Egitmenler.Add(new DersEgitmen { KullaniciId = id });
        db.DersAcilislari.Add(acilis);

        islemKaydi.Ekle(yapanId, "Ders açıldı", $"Ders #{dersId}, dönem #{donemId}");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam("Ders bu dönem için açıldı.");
    }

    public async Task<IslemSonucu> EgitmenleriGuncelleAsync(int acilisId, IReadOnlyCollection<int> egitmenIdleri, int yapanId)
    {
        var acilis = await db.DersAcilislari.Include(a => a.Egitmenler).Include(a => a.Ders)
            .FirstOrDefaultAsync(a => a.Id == acilisId);
        if (acilis == null) return IslemSonucu.Hata("Ders açılışı bulunamadı.");

        var hata = await EgitmenleriDogrulaAsync(egitmenIdleri);
        if (hata != null) return IslemSonucu.Hata(hata);

        var yeni = egitmenIdleri.ToHashSet();
        var eskiIdler = acilis.Egitmenler.Select(e => e.KullaniciId).ToList();
        var eskiAdlar = await db.Users.Where(u => eskiIdler.Contains(u.Id)).Select(u => u.AdSoyad).ToListAsync();
        acilis.Egitmenler.Where(e => !yeni.Contains(e.KullaniciId)).ToList().ForEach(e => acilis.Egitmenler.Remove(e));
        foreach (var id in yeni.Where(id => acilis.Egitmenler.All(e => e.KullaniciId != id)))
            acilis.Egitmenler.Add(new DersEgitmen { KullaniciId = id });

        islemKaydi.Ekle(yapanId, "Eğitmenler güncellendi", $"{acilis.Ders.Kod} açılış #{acilisId}", acilisId,
            string.Join(", ", eskiAdlar), string.Join(", ", await db.Users.Where(u => yeni.Contains(u.Id)).Select(u => u.AdSoyad).ToListAsync()));
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam($"{acilis.Ders.Kod} eğitmenleri güncellendi.");
    }

    public async Task<IslemSonucu> AcilisSilAsync(int acilisId, int yapanId)
    {
        var acilis = await db.DersAcilislari.Include(a => a.Ders).FirstOrDefaultAsync(a => a.Id == acilisId);
        if (acilis == null) return IslemSonucu.Hata("Ders açılışı bulunamadı.");
        if (await db.Sinavlar.AnyAsync(s => s.DersAcilisId == acilisId))
            return IslemSonucu.Hata("Sınav girilmiş ders açılışı kaldırılamaz.");

        db.DersAcilislari.Remove(acilis);
        islemKaydi.Ekle(yapanId, "Ders açılışı kaldırıldı", $"{acilis.Ders.Kod} açılış #{acilisId}");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam($"{acilis.Ders.Kod} bu dönemden kaldırıldı.");
    }

    /// <summary>
    /// Kaynak dönemde açılmış dersleri, aynı eğitmenlerle hedef döneme açar (hedefte zaten açık olanlar atlanır).
    /// Her dönem başında tek tıkla hazırlık için.
    /// </summary>
    public async Task<IslemSonucu> AcilislariKopyalaAsync(int kaynakDonemId, int hedefDonemId, int yapanId, int? bolumId = null)
    {
        if (kaynakDonemId == hedefDonemId) return IslemSonucu.Hata("Kaynak ve hedef dönem aynı olamaz.");

        var mevcut = await db.DersAcilislari.Where(a => a.DonemId == hedefDonemId).Select(a => a.DersId).ToListAsync();
        var kaynaklar = await db.DersAcilislari.Include(a => a.Egitmenler)
            .Where(a => a.DonemId == kaynakDonemId && !mevcut.Contains(a.DersId) && (bolumId == null || a.Ders.BolumId == bolumId))
            .ToListAsync();

        var aktifEgitmenler = await db.Users.Where(u => u.Aktif).Select(u => u.Id).ToListAsync();
        foreach (var k in kaynaklar)
        {
            var yeni = new DersAcilis { DersId = k.DersId, DonemId = hedefDonemId };
            // Yardımcılık o dönemle sınırlıdır; yeni döneme yalnızca sorumlu eğitmenler taşınır.
            foreach (var e in k.Egitmenler.Where(e => !e.Yardimci && aktifEgitmenler.Contains(e.KullaniciId)))
                yeni.Egitmenler.Add(new DersEgitmen { KullaniciId = e.KullaniciId });
            db.DersAcilislari.Add(yeni);
        }

        islemKaydi.Ekle(yapanId, "Ders açılışları kopyalandı", $"Dönem #{kaynakDonemId} → #{hedefDonemId}: {kaynaklar.Count} ders");
        await db.SaveChangesAsync();
        return kaynaklar.Count == 0
            ? IslemSonucu.Tamam("Kopyalanacak yeni ders yok; hepsi zaten açılmış.")
            : IslemSonucu.Tamam($"{kaynaklar.Count} ders eğitmenleriyle birlikte açıldı.");
    }

    // ---------- Yardımcı öğretim elemanı (dersin sorumlusu atar / kaldırır; yetki kontrolü controller'da) ----------

    public async Task<IslemSonucu> YardimciEkleAsync(int acilisId, int kullaniciId, int yapanId)
    {
        var acilis = await db.DersAcilislari.Include(a => a.Egitmenler).Include(a => a.Ders).FirstOrDefaultAsync(a => a.Id == acilisId);
        if (acilis == null) return IslemSonucu.Hata("Ders açılışı bulunamadı.");
        if (acilis.Egitmenler.Any(e => e.KullaniciId == kullaniciId)) return IslemSonucu.Hata("Bu kişi zaten dersin eğitmenlerinden.");
        var kisi = await EgitmenAdaylari().Where(u => u.Id == kullaniciId).Select(u => u.AdSoyad).FirstOrDefaultAsync();
        if (kisi == null) return IslemSonucu.Hata("Seçilen kişi öğretim elemanı değil veya pasif.");

        acilis.Egitmenler.Add(new DersEgitmen { KullaniciId = kullaniciId, Yardimci = true });
        islemKaydi.Ekle(yapanId, "Yardımcı atandı", $"{acilis.Ders.Kod} açılış #{acilisId}: kullanıcı #{kullaniciId} ({kisi})");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam($"{kisi} bu derse yardımcı öğretim elemanı olarak atandı.");
    }

    public async Task<IslemSonucu> YardimciKaldirAsync(int acilisId, int kullaniciId, int yapanId)
    {
        var kayit = await db.DersEgitmenleri.Include(e => e.Kullanici).Include(e => e.DersAcilis).ThenInclude(a => a.Ders)
            .FirstOrDefaultAsync(e => e.DersAcilisId == acilisId && e.KullaniciId == kullaniciId && e.Yardimci);
        if (kayit == null) return IslemSonucu.Hata("Yardımcı bulunamadı.");

        db.DersEgitmenleri.Remove(kayit);
        islemKaydi.Ekle(yapanId, "Yardımcı yetkisi kaldırıldı", $"{kayit.DersAcilis.Ders.Kod} açılış #{acilisId}: kullanıcı #{kullaniciId} ({kayit.Kullanici.AdSoyad})");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam($"{kayit.Kullanici.AdSoyad} artık bu dersin yardımcısı değil.");
    }

    /// <summary>Eğitmen olarak atanabilecek kişiler: öğretim elemanı rolüne sahip aktif kullanıcılar.</summary>
    public IQueryable<Kullanici> EgitmenAdaylari() =>
        db.Users.Where(u => u.Aktif && db.UserRoles.Any(ur => ur.UserId == u.Id &&
                                db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roller.OgretimElemani)));

    private async Task<string?> EgitmenleriDogrulaAsync(IReadOnlyCollection<int> idler)
    {
        if (idler.Count == 0) return null; // eğitmen sonradan da atanabilir
        var gecerli = await EgitmenAdaylari().CountAsync(u => idler.Contains(u.Id));
        return gecerli == idler.Distinct().Count() ? null : "Seçilen kişilerden biri öğretim elemanı değil veya pasif.";
    }
}
