using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Services.Dosya;

/// <summary>
/// Optik form formatı yönetimi. Sistem yöneticisi veya bölüm başkanı yeni format önerir;
/// dekan onaylayınca yürürlüğe girer ve önceki format yürürlükten kalkar.
/// Daha önce girilmiş sınavlar kendi formatlarıyla (Sinav.OptikFormSablonuId) okunmaya devam eder.
/// </summary>
public class OptikFormServisi(AppDbContext db, IslemKaydiServisi islemKaydi)
{
    public Task<OptikFormSablonu?> YururluktekiAsync() =>
        db.OptikFormSablonlari.AsNoTracking().FirstOrDefaultAsync(s => s.Yururlukte);

    public async Task<IslemSonucu> OneriOlusturAsync(OptikFormSablonu oneri, int onerenId)
    {
        var hatalar = OptikDosyaOkuyucu.SablonuDogrula(oneri);
        if (hatalar.Count > 0) return IslemSonucu.Hata(string.Join(" ", hatalar));
        if (string.IsNullOrWhiteSpace(oneri.Ad)) return IslemSonucu.Hata("Formata bir ad verin.");
        if (await db.OptikFormSablonlari.AnyAsync(s => s.OnayDurumu == OnayDurumu.Beklemede))
            return IslemSonucu.Hata("Yürürlüğe konmamış bir taslak zaten var. Önce onu yürürlüğe koyun ya da reddedin.");

        var yeni = new OptikFormSablonu
        {
            Ad = oneri.Ad.Trim(),
            Aciklama = string.IsNullOrWhiteSpace(oneri.Aciklama) ? null : oneri.Aciklama.Trim(),
            NumaraBaslangic = oneri.NumaraBaslangic, NumaraUzunluk = oneri.NumaraUzunluk,
            SinavTuruBaslangic = oneri.SinavTuruBaslangic, SinavTuruUzunluk = oneri.SinavTuruUzunluk,
            AdSoyadBaslangic = oneri.AdSoyadBaslangic, AdSoyadUzunluk = oneri.AdSoyadUzunluk,
            KitapcikBaslangic = oneri.KitapcikBaslangic, KitapcikUzunluk = oneri.KitapcikUzunluk,
            CevapBaslangic = oneri.CevapBaslangic, CevapUzunluk = oneri.CevapUzunluk,
            CevapAnahtariNumarasi = oneri.CevapAnahtariNumarasi.Trim(),
            OnerenId = onerenId,
            OnayDurumu = OnayDurumu.Beklemede
        };
        db.OptikFormSablonlari.Add(yeni);
        islemKaydi.Ekle(onerenId, "Optik form şablonu taslağı oluşturuldu", yeni.Ad);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam("Şablon taslağı kaydedildi. Bir optik dosyayla deneyip yürürlüğe koyabilirsiniz.");
    }

    public async Task<IslemSonucu> KararVerAsync(int id, int dekanId, bool onay, string? redGerekcesi)
    {
        var sablon = await db.OptikFormSablonlari.FindAsync(id);
        if (sablon == null) return IslemSonucu.Hata("Öneri bulunamadı.");
        if (sablon.OnayDurumu != OnayDurumu.Beklemede) return IslemSonucu.Hata("Bu öneri için daha önce karar verilmiş.");
        if (!onay && string.IsNullOrWhiteSpace(redGerekcesi)) return IslemSonucu.Hata("Reddetme gerekçesi yazın.");

        sablon.OnayDurumu = onay ? OnayDurumu.Onaylandi : OnayDurumu.Reddedildi;
        sablon.OnaylayanId = dekanId;
        sablon.OnayTarihi = DateTime.Now;
        sablon.RedGerekcesi = onay ? null : redGerekcesi!.Trim();

        if (onay)
        {
            foreach (var eski in await db.OptikFormSablonlari.Where(s => s.Yururlukte).ToListAsync())
                eski.Yururlukte = false;
            sablon.Yururlukte = true;
        }

        islemKaydi.Ekle(dekanId, onay ? "Optik format onaylandı" : "Optik format reddedildi", sablon.Ad);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam(onay ? $"\"{sablon.Ad}\" yürürlüğe girdi. Yeni optik dosyaları bu formatla okunacak." : "Öneri reddedildi.");
    }
}
