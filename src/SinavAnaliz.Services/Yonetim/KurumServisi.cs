using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Services.Yonetim;

/// <summary>Fakülte, bölüm ve dönem tanımları.</summary>
public class KurumServisi(AppDbContext db, IslemKaydiServisi islemKaydi)
{
    // ---------- Fakülte ----------

    public async Task<IslemSonucu> FakulteKaydetAsync(int? id, string ad, int yapanId)
    {
        ad = ad.Trim();
        if (ad.Length < 3) return IslemSonucu.Hata("Fakülte adı en az 3 karakter olmalı.");
        if (await db.Fakulteler.AnyAsync(f => f.Ad == ad && f.Id != id)) return IslemSonucu.Hata("Bu adla bir fakülte zaten var.");

        if (id == null)
            db.Fakulteler.Add(new Fakulte { Ad = ad });
        else
        {
            var fakulte = await db.Fakulteler.FindAsync(id);
            if (fakulte == null) return IslemSonucu.Hata("Fakülte bulunamadı.");
            fakulte.Ad = ad;
        }

        islemKaydi.Ekle(yapanId, id == null ? "Fakülte eklendi" : "Fakülte güncellendi", ad);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam(id == null ? "Fakülte eklendi." : "Fakülte güncellendi.");
    }

    public async Task<IslemSonucu> FakulteSilAsync(int id, int yapanId)
    {
        var fakulte = await db.Fakulteler.Include(f => f.Bolumler).FirstOrDefaultAsync(f => f.Id == id);
        if (fakulte == null) return IslemSonucu.Hata("Fakülte bulunamadı.");
        if (fakulte.Bolumler.Count > 0) return IslemSonucu.Hata("Bölümü olan fakülte silinemez. Önce bölümleri silin.");

        db.Fakulteler.Remove(fakulte);
        islemKaydi.Ekle(yapanId, "Fakülte silindi", fakulte.Ad);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam("Fakülte silindi.");
    }

    // ---------- Bölüm ----------

    public async Task<IslemSonucu> BolumKaydetAsync(int? id, int fakulteId, string ad, int yapanId, string? bolognaAdresi = null)
    {
        ad = ad.Trim();
        var bologna = Bologna.BolognaServisi.ProgramAdresiniCoz(bolognaAdresi);
        if (!string.IsNullOrWhiteSpace(bolognaAdresi) && bologna == null)
            return IslemSonucu.Hata("Bologna adresi anlaşılamadı. Örnek: teknoloji_fakultesi-bilgisayar_muhendisligi");
        if (ad.Length < 3) return IslemSonucu.Hata("Bölüm adı en az 3 karakter olmalı.");
        if (!await db.Fakulteler.AnyAsync(f => f.Id == fakulteId)) return IslemSonucu.Hata("Fakülte bulunamadı.");
        if (await db.Bolumler.AnyAsync(b => b.FakulteId == fakulteId && b.Ad == ad && b.Id != id))
            return IslemSonucu.Hata("Bu fakültede aynı adla bir bölüm zaten var.");

        if (id == null)
            db.Bolumler.Add(new Bolum { Ad = ad, FakulteId = fakulteId, BolognaAdresi = bologna });
        else
        {
            var bolum = await db.Bolumler.FindAsync(id);
            if (bolum == null) return IslemSonucu.Hata("Bölüm bulunamadı.");
            bolum.Ad = ad;
            bolum.FakulteId = fakulteId;
            bolum.BolognaAdresi = bologna;
        }

        islemKaydi.Ekle(yapanId, id == null ? "Bölüm eklendi" : "Bölüm güncellendi", ad);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam(id == null ? "Bölüm eklendi." : "Bölüm güncellendi.");
    }

    public async Task<IslemSonucu> BolumSilAsync(int id, int yapanId)
    {
        var bolum = await db.Bolumler.FindAsync(id);
        if (bolum == null) return IslemSonucu.Hata("Bölüm bulunamadı.");
        if (await db.Dersler.AnyAsync(d => d.BolumId == id)) return IslemSonucu.Hata("Dersi olan bölüm silinemez.");
        if (await db.Users.AnyAsync(u => u.BolumId == id)) return IslemSonucu.Hata("Kullanıcısı olan bölüm silinemez.");

        db.Bolumler.Remove(bolum);
        islemKaydi.Ekle(yapanId, "Bölüm silindi", bolum.Ad);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam("Bölüm silindi.");
    }

    // ---------- Dönem ----------

    /// <summary>Akademik yıl "2026-2027" biçiminde ve ardışık iki yıl olmalı.</summary>
    public static bool AkademikYilGecerliMi(string yil)
    {
        var p = yil.Split('-');
        return p.Length == 2
               && p[0].Length == 4 && p[1].Length == 4
               && int.TryParse(p[0], out var bas) && int.TryParse(p[1], out var bit)
               && bas is >= 2000 and <= 2100 && bit == bas + 1;
    }

    public async Task<IslemSonucu> DonemEkleAsync(string akademikYil, Yariyil yariyil, bool aktifYap, int yapanId)
    {
        akademikYil = akademikYil.Trim();
        if (!AkademikYilGecerliMi(akademikYil)) return IslemSonucu.Hata("Akademik yıl 2026-2027 biçiminde olmalı.");
        if (await db.Donemler.AnyAsync(d => d.AkademikYil == akademikYil && d.Yariyil == yariyil))
            return IslemSonucu.Hata("Bu dönem zaten tanımlı.");

        var donem = new Donem { AkademikYil = akademikYil, Yariyil = yariyil };
        db.Donemler.Add(donem);
        if (aktifYap || !await db.Donemler.AnyAsync(d => d.Aktif))
            await TekAktifYapAsync(donem);

        islemKaydi.Ekle(yapanId, "Dönem eklendi", donem.Ad);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam($"{donem.Ad} eklendi.");
    }

    public async Task<IslemSonucu> DonemAktifYapAsync(int id, int yapanId)
    {
        var donem = await db.Donemler.FindAsync(id);
        if (donem == null) return IslemSonucu.Hata("Dönem bulunamadı.");

        await TekAktifYapAsync(donem);
        islemKaydi.Ekle(yapanId, "Aktif dönem değişti", donem.Ad);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam($"Aktif dönem: {donem.Ad}.");
    }

    /// <summary>Dönemi kapatır (arşivler) ya da yeniden açar. Kapalı dönemde hiçbir ders değiştirilemez.</summary>
    public async Task<IslemSonucu> DonemKapatAsync(int id, bool kapat, int yapanId)
    {
        var donem = await db.Donemler.FindAsync(id);
        if (donem == null) return IslemSonucu.Hata("Dönem bulunamadı.");
        if ((donem.KapanisTarihi != null) == kapat) return IslemSonucu.Hata(kapat ? "Dönem zaten kapalı." : "Dönem zaten açık.");

        donem.KapanisTarihi = kapat ? DateTime.Now : null;
        if (kapat) await Analiz.NotKurallari.SabitleAsync(db, await db.DersAcilislari.Where(a => a.DonemId == id).ToListAsync());
        islemKaydi.Ekle(yapanId, kapat ? "Dönem kapatıldı ve arşivlendi" : "Dönem yeniden açıldı", donem.Ad);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam(kapat
            ? $"{donem.Ad} kapatıldı ve arşivlendi. Dönemin dersleri artık salt okunur."
            : $"{donem.Ad} yeniden açıldı.");
    }

    public async Task<IslemSonucu> DonemSilAsync(int id, int yapanId)
    {
        var donem = await db.Donemler.FindAsync(id);
        if (donem == null) return IslemSonucu.Hata("Dönem bulunamadı.");
        if (donem.Aktif) return IslemSonucu.Hata("Aktif dönem silinemez. Önce başka bir dönemi aktif yapın.");
        if (await db.DersAcilislari.AnyAsync(a => a.DonemId == id)) return IslemSonucu.Hata("Ders açılmış dönem silinemez.");

        db.Donemler.Remove(donem);
        islemKaydi.Ekle(yapanId, "Dönem silindi", donem.Ad);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam("Dönem silindi.");
    }

    private async Task TekAktifYapAsync(Donem donem)
    {
        foreach (var d in await db.Donemler.Where(d => d.Aktif).ToListAsync())
            d.Aktif = false;
        donem.Aktif = true;
    }
}
