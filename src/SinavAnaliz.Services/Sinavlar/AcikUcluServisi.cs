using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Services.Sinavlar;

/// <summary>Bir öğrencinin açık uçlu sınav puanları (soru no → puan; null = girilmedi).</summary>
public record OgrenciPuanGirdisi(int OgrenciId, bool Girmedi, IReadOnlyDictionary<int, decimal?> Puanlar);

/// <summary>
/// Açık uçlu sınav: öğrenci cevap kâğıtları sisteme girmez; hoca kâğıdı okur ve her sorunun puanını girer
/// (toplantı notu). Adımlar: 1) Sorular ve puanları → 2) Puan girişi → 3) Öğrenme çıktıları.
/// </summary>
public class AcikUcluServisi(AppDbContext db, IslemKaydiServisi islemKaydi)
{
    /// <summary>Yönerge 5/5: yazılı sınavda bir sorunun değeri 30 puanı aşamaz.</summary>
    public const decimal SoruBasinaEnFazla = 30;

    /// <summary>Yönerge 5/3: yazılı sınavda en az 5 soru.</summary>
    public const int EnAzSoru = 5;

    public async Task<IslemSonucu> SorulariKaydetAsync(int sinavId, IReadOnlyList<decimal> maxPuanlar, int yapanId)
    {
        var sinav = await db.Sinavlar.Include(s => s.Sorular).FirstOrDefaultAsync(s => s.Id == sinavId);
        if (sinav == null) return IslemSonucu.Hata("Sınav bulunamadı.");

        if (maxPuanlar.Count is < 1 or > 50) return IslemSonucu.Hata("Soru sayısı 1 ile 50 arasında olmalı.");
        for (var i = 0; i < maxPuanlar.Count; i++)
        {
            if (maxPuanlar[i] <= 0) return IslemSonucu.Hata($"{i + 1}. sorunun puanı 0'dan büyük olmalı.");
            if (maxPuanlar[i] > SoruBasinaEnFazla) return IslemSonucu.Hata($"{i + 1}. soru: Yönergeye göre bir sorunun değeri {SoruBasinaEnFazla:0} puanı aşamaz.");
        }
        var toplam = maxPuanlar.Sum();
        if (toplam != sinav.ToplamPuan) return IslemSonucu.Hata($"Soru puanlarının toplamı {sinav.ToplamPuan:0} olmalı, şu an {toplam:0.##}.");

        // Girilmiş puanlar yeni üst sınırları aşıyorsa kaydetme; hoca önce puanı düzeltsin.
        var asanlar = await db.SoruPuanlari
            .Where(p => p.Soru.SinavId == sinavId)
            .Select(p => new { p.Soru.No, p.Puan, p.SinavSonucu.Ogrenci.Numara })
            .ToListAsync();
        var asan = asanlar.FirstOrDefault(p => p.No <= maxPuanlar.Count && p.Puan > maxPuanlar[p.No - 1]);
        if (asan != null)
            return IslemSonucu.Hata($"{asan.Numara} numaralı öğrencinin {asan.No}. sorudan aldığı {asan.Puan:0.##} puan, yeni üst sınırı ({maxPuanlar[asan.No - 1]:0.##}) aşıyor.");

        var silinecekler = sinav.Sorular.Where(s => s.No > maxPuanlar.Count).ToList();
        if (silinecekler.Count > 0)
        {
            var idler = silinecekler.Select(s => s.Id).ToList();
            await db.SoruPuanlari.Where(p => idler.Contains(p.SoruId)).ExecuteDeleteAsync();
            foreach (var s in silinecekler) sinav.Sorular.Remove(s);
        }

        var mevcut = sinav.Sorular.ToDictionary(s => s.No);
        for (var no = 1; no <= maxPuanlar.Count; no++)
        {
            if (!mevcut.TryGetValue(no, out var soru)) sinav.Sorular.Add(soru = new Soru { No = no });
            soru.MaxPuan = maxPuanlar[no - 1];
        }

        sinav.SoruSayisi = maxPuanlar.Count;
        if (sinav.Durum < SinavDurumu.Puanlar) sinav.Durum = SinavDurumu.Puanlar;
        sinav.GuncellemeTarihi = DateTime.Now;
        islemKaydi.Ekle(yapanId, "Açık uçlu sorular kaydedildi", $"Sınav #{sinavId}: {string.Join(" + ", maxPuanlar.Select(p => p.ToString("0.##")))}");
        await db.SaveChangesAsync();

        if (silinecekler.Count > 0) await ToplamlariYenileAsync(sinavId);
        var mesaj = "Sorular kaydedildi.";
        if (maxPuanlar.Count < EnAzSoru) mesaj += $" Not: Ölçme ve Değerlendirme Yönergesi Madde 5(3)'e göre yazılı sınavda en az {EnAzSoru} soru olmalı.";
        return IslemSonucu.Tamam(mesaj);
    }

    /// <summary>
    /// Girdide olan öğrencilerin puanlarını kaydeder. Bir satırda bazı hücreler boşsa 0 sayılır;
    /// satır tamamen boşsa (ve "girmedi" işaretli değilse) o öğrenci henüz girilmemiş sayılır ve dokunulmaz.
    /// Sınav tamamlandıktan sonra yapılan her değişiklik gerekçe ister ve <see cref="NotDegisikligi"/> olarak saklanır.
    /// </summary>
    public async Task<IslemSonucu> PuanlariKaydetAsync(int sinavId, IReadOnlyList<OgrenciPuanGirdisi> girdiler, int yapanId, string? gerekce = null)
    {
        var sinav = await db.Sinavlar.Include(s => s.Sorular).Include(s => s.Sonuclar).ThenInclude(r => r.SoruPuanlari)
            .AsSplitQuery().FirstOrDefaultAsync(s => s.Id == sinavId);
        if (sinav == null) return IslemSonucu.Hata("Sınav bulunamadı.");
        if (sinav.Sorular.Count == 0) return IslemSonucu.Hata("Önce soruları ve puanlarını kaydedin.");

        var kayitlilar = await db.DersKayitlari.Where(k => k.DersAcilisId == sinav.DersAcilisId)
            .Select(k => new { k.OgrenciId, k.Ogrenci.Numara }).ToDictionaryAsync(k => k.OgrenciId, k => k.Numara);
        var sorular = sinav.Sorular.OrderBy(s => s.No).ToList();
        var sonuclar = sinav.Sonuclar.ToDictionary(s => s.OgrenciId);
        var bosHucre = 0;
        var girilmeyen = 0;
        var tamamlandi = sinav.Durum == SinavDurumu.Tamamlandi;
        var degisiklikler = new List<NotDegisikligi>();

        foreach (var g in girdiler)
        {
            if (!g.Girmedi && sorular.All(s => g.Puanlar.GetValueOrDefault(s.No) == null))
            {
                if (!sonuclar.ContainsKey(g.OgrenciId)) girilmeyen++;
                continue;
            }

            if (!kayitlilar.TryGetValue(g.OgrenciId, out var numara)) return IslemSonucu.Hata("Listede olmayan bir öğrenci için puan gönderildi.");

            foreach (var soru in sorular)
            {
                var p = g.Puanlar.GetValueOrDefault(soru.No);
                if (p is < 0) return IslemSonucu.Hata($"{numara}, {soru.No}. soru: puan negatif olamaz.");
                if (p > soru.MaxPuan) return IslemSonucu.Hata($"{numara}, {soru.No}. soru: {p:0.##} puan, sorunun değerini ({soru.MaxPuan:0.##}) aşıyor.");
            }

            if (!sonuclar.TryGetValue(g.OgrenciId, out var sonuc))
            {
                sonuc = new SinavSonucu { OgrenciId = g.OgrenciId };
                sinav.Sonuclar.Add(sonuc);
                sonuclar[g.OgrenciId] = sonuc;
            }

            // Değişiklik izi için önceki hâl (yeni satırda Id = 0)
            var oncekiVar = sonuc.Id != 0;
            var oncekiGirmedi = sonuc.Girmedi;
            decimal? oncekiPuan = oncekiVar && !sonuc.Girmedi ? sonuc.Puan : null;
            var oncekiSorular = sonuc.SoruPuanlari.ToDictionary(p => p.SoruId, p => p.Puan);

            sonuc.Girmedi = g.Girmedi;
            sonuc.SoruPuanlari.Clear();
            if (g.Girmedi)
                sonuc.HesaplananPuan = 0;
            else
            {
                foreach (var soru in sorular)
                {
                    var p = g.Puanlar.GetValueOrDefault(soru.No);
                    if (p == null) bosHucre++;
                    sonuc.SoruPuanlari.Add(new SoruPuani { Soru = soru, Puan = Math.Round(p ?? 0, 2) });
                }
                sonuc.HesaplananPuan = Math.Round(sonuc.SoruPuanlari.Sum(x => x.Puan), 2);
            }

            if (!tamamlandi) continue;
            string? ayrinti;
            if (!oncekiVar || oncekiGirmedi != g.Girmedi)
                ayrinti = g.Girmedi ? "Sınava girmedi olarak işaretlendi" : oncekiVar ? "\"Girmedi\" işareti kaldırıldı" : "Puan ilk kez girildi";
            else
            {
                var farklar = sorular
                    .Select(s => (s.No, Eski: oncekiSorular.GetValueOrDefault(s.Id), Yeni: Math.Round(g.Puanlar.GetValueOrDefault(s.No) ?? 0, 2)))
                    .Where(x => !g.Girmedi && x.Eski != x.Yeni)
                    .Select(x => $"S{x.No}: {x.Eski:0.##} → {x.Yeni:0.##}")
                    .ToList();
                ayrinti = farklar.Count > 0 ? string.Join(", ", farklar) : null;
            }
            if (ayrinti != null)
                degisiklikler.Add(new NotDegisikligi
                {
                    SinavId = sinavId, OgrenciId = g.OgrenciId, KullaniciId = yapanId,
                    EskiPuan = oncekiPuan, YeniPuan = g.Girmedi ? null : sonuc.HesaplananPuan, Ayrinti = ayrinti
                });
        }

        if (degisiklikler.Count > 0)
        {
            if (string.IsNullOrWhiteSpace(gerekce))
                return IslemSonucu.Hata($"Sınav tamamlanmıştı; {degisiklikler.Count} öğrencinin puanı değişiyor. Değişikliğin gerekçesini yazın. Hiçbir puan kaydedilmedi.");
            foreach (var d in degisiklikler) d.Gerekce = gerekce.Trim();
            db.NotDegisiklikleri.AddRange(degisiklikler);
        }

        if (sinav.Durum < SinavDurumu.OgrenmeCiktilari) sinav.Durum = SinavDurumu.OgrenmeCiktilari;
        sinav.GuncellemeTarihi = DateTime.Now;
        islemKaydi.Ekle(yapanId, "Açık uçlu puanlar kaydedildi", $"Sınav #{sinavId}: {girdiler.Count} öğrenci");
        await db.SaveChangesAsync();

        var mesaj = "Puanlar kaydedildi.";
        if (bosHucre > 0) mesaj += $" Boş bırakılan {bosHucre} hücre 0 puan sayıldı.";
        if (girilmeyen > 0) mesaj += $" {girilmeyen} öğrencinin puanı henüz girilmedi (sınava girmediyse işaretleyin).";
        return IslemSonucu.Tamam(mesaj);
    }

    private async Task ToplamlariYenileAsync(int sinavId)
    {
        var sonuclar = await db.SinavSonuclari.Include(s => s.SoruPuanlari).Where(s => s.SinavId == sinavId).ToListAsync();
        foreach (var s in sonuclar.Where(s => !s.Girmedi))
            s.HesaplananPuan = Math.Round(s.SoruPuanlari.Sum(p => p.Puan), 2);
        await db.SaveChangesAsync();
    }
}
