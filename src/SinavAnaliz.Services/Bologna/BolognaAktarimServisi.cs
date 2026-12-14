using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Services.Sinavlar;

namespace SinavAnaliz.Services.Bologna;

/// <param name="Aktarilanlar">"3301354 (8 çıktı)" gibi.</param>
/// <param name="Sorunlular">Çıktısı getirilemeyen dersler ve nedeni.</param>
/// <param name="Atlanan">Zaten öğrenme çıktısı olduğu için dokunulmayan ders sayısı.</param>
public record TopluAktarimSonucu(List<string> Aktarilanlar, List<string> Sorunlular, int Atlanan);

/// <summary>
/// Bir dönemde açılan derslerin öğrenme çıktılarını Bologna'dan toplu getirir. Yalnızca henüz çıktısı olmayan
/// derslere dokunur; hocanın girdiği ya da düzenlediği çıktılar hiçbir zaman değişmez.
/// </summary>
public class BolognaAktarimServisi(AppDbContext db, BolognaServisi bologna, OgrenmeCiktisiServisi ciktilar)
{
    public async Task<TopluAktarimSonucu> DonemCiktilariniAktarAsync(int donemId, int yapanId, CancellationToken iptal = default, int? bolumId = null)
    {
        var acilislar = await db.DersAcilislari.AsNoTracking()
            .Where(a => a.DonemId == donemId && a.KesinlesmeTarihi == null && (bolumId == null || a.Ders.BolumId == bolumId))
            .OrderBy(a => a.Ders.Kod)
            .Select(a => new { a.Id, a.Ders.Kod, a.Ders.Bolum.BolognaAdresi, BolumAdi = a.Ders.Bolum.Ad, CiktiVar = a.OgrenmeCiktilari.Any() })
            .ToListAsync(iptal);

        var sonuc = new TopluAktarimSonucu([], [], acilislar.Count(a => a.CiktiVar));
        foreach (var a in acilislar.Where(a => !a.CiktiVar))
        {
            if (a.BolognaAdresi == null)
            {
                sonuc.Sorunlular.Add($"{a.Kod}: {a.BolumAdi} bölümünün Bologna adresi tanımlı değil");
                continue;
            }

            var (ders, hata) = await bologna.DersGetirAsync(a.BolognaAdresi, a.Kod, iptal);
            if (ders == null) { sonuc.Sorunlular.Add($"{a.Kod}: {hata}"); continue; }
            if (ders.Ciktilar.Count == 0) { sonuc.Sorunlular.Add($"{a.Kod}: Bologna'da öğrenim çıktısı girilmemiş"); continue; }

            var eklenen = await ciktilar.BolognaCiktilariniEkleAsync(a.Id, ders.Ciktilar, yapanId);
            sonuc.Aktarilanlar.Add($"{a.Kod} ({eklenen} çıktı)");
        }
        return sonuc;
    }
}
