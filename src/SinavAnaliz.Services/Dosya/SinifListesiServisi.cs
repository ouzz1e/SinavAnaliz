using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Services.Dosya;

public record SinifListesiAktarimi(int Eklenen, int Guncellenen, int Cikarilan, int KorunanSonucluCikarilmayan);

/// <summary>OBİS sınıf listesini (NÖ veya İÖ) bir ders açılışına aktarır.</summary>
public class SinifListesiServisi(AppDbContext db, IslemKaydiServisi islemKaydi)
{
    /// <summary>
    /// Listedeki öğrencileri derse kaydeder. Öğrenci sistemde yoksa oluşturulur, varsa adı güncellenir.
    /// Aynı öğretim türünün eski listesinde olup yeni listede olmayanlar dersten çıkarılır;
    /// ancak sınav sonucu girilmiş öğrenci notları kaybolmasın diye çıkarılmaz.
    /// </summary>
    public async Task<(IslemSonucu Sonuc, SinifListesiAktarimi? Ozet)> AktarAsync(
        int acilisId, OgretimTuru tur, IReadOnlyList<ListedekiOgrenci> liste, int yapanId)
    {
        if (liste.Count == 0) return (IslemSonucu.Hata("Listede aktarılacak öğrenci yok."), null);
        if (!await db.DersAcilislari.AnyAsync(a => a.Id == acilisId)) return (IslemSonucu.Hata("Ders bulunamadı."), null);

        var numaralar = liste.Select(o => o.Numara).ToList();
        var mevcutOgrenciler = await db.Ogrenciler.Where(o => numaralar.Contains(o.Numara)).ToDictionaryAsync(o => o.Numara);
        var kayitlar = await db.DersKayitlari.Include(k => k.Ogrenci).Where(k => k.DersAcilisId == acilisId).ToListAsync();

        int eklenen = 0, guncellenen = 0;
        foreach (var satir in liste)
        {
            if (!mevcutOgrenciler.TryGetValue(satir.Numara, out var ogrenci))
            {
                ogrenci = new Ogrenci { Numara = satir.Numara, AdSoyad = satir.AdSoyad };
                db.Ogrenciler.Add(ogrenci);
                mevcutOgrenciler[satir.Numara] = ogrenci;
            }
            else if (satir.AdSoyad.Length > 0 && ogrenci.AdSoyad != satir.AdSoyad)
            {
                ogrenci.AdSoyad = satir.AdSoyad;
            }

            var kayit = kayitlar.FirstOrDefault(k => k.Ogrenci.Numara == satir.Numara);
            if (kayit == null)
            {
                db.DersKayitlari.Add(new DersKaydi { DersAcilisId = acilisId, Ogrenci = ogrenci, OgretimTuru = tur });
                eklenen++;
            }
            else if (kayit.OgretimTuru != tur)
            {
                kayit.OgretimTuru = tur; // öğrenci NÖ ↔ İÖ geçiş yapmış
                guncellenen++;
            }
        }

        // Bu öğretim türünün eski listesinden düşenler
        var yeniNumaralar = numaralar.ToHashSet();
        var dusenler = kayitlar.Where(k => k.OgretimTuru == tur && !yeniNumaralar.Contains(k.Ogrenci.Numara)).ToList();
        var sonucluOgrenciler = await db.SinavSonuclari
            .Where(s => s.Sinav.DersAcilisId == acilisId)
            .Select(s => s.OgrenciId).Distinct().ToListAsync();

        var cikarilacak = dusenler.Where(k => !sonucluOgrenciler.Contains(k.OgrenciId)).ToList();
        db.DersKayitlari.RemoveRange(cikarilacak);

        var ozet = new SinifListesiAktarimi(eklenen, guncellenen, cikarilacak.Count, dusenler.Count - cikarilacak.Count);
        islemKaydi.Ekle(yapanId, "Sınıf listesi yüklendi",
            $"Açılış #{acilisId}, {tur}: {liste.Count} öğrenci (+{eklenen}, ~{guncellenen}, -{cikarilacak.Count})");
        await db.SaveChangesAsync();

        var mesaj = $"{(tur == OgretimTuru.NormalOgretim ? "Normal öğretim" : "İkinci öğretim")} listesi yüklendi: " +
                    $"{liste.Count} öğrenci ({eklenen} yeni" +
                    (guncellenen > 0 ? $", {guncellenen} öğretim türü değişti" : "") +
                    (cikarilacak.Count > 0 ? $", {cikarilacak.Count} listeden çıktı" : "") + ").";
        if (ozet.KorunanSonucluCikarilmayan > 0)
            mesaj += $" {ozet.KorunanSonucluCikarilmayan} öğrenci yeni listede yok ama sınav sonucu olduğu için korundu.";

        return (IslemSonucu.Tamam(mesaj), ozet);
    }
}
