using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services.Sinavlar;

namespace SinavAnaliz.Services.Analiz;

/// <summary>Örnek kâğıttaki bir sorunun durumu.</summary>
/// <param name="Cevap">Çoktan seçmelide öğrencinin işaretlediği şık (A kitapçığına göre); boşsa null.</param>
/// <param name="Dogru">Çoktan seçmelide doğru şık.</param>
public record OrnekSoru(int No, decimal Puan, decimal MaxPuan, string? Cevap, string? Dogru, bool Iptal);

public record OrnekKagit(string Numara, string AdSoyad, decimal Toplam, int DogruSayisi, int YanlisSayisi, int BosSayisi, List<OrnekSoru> Sorular);

/// <param name="Grup">"Yüksek", "Orta", "Düşük".</param>
public record OrnekKagitGrubu(string Grup, string Aciklama, List<OrnekKagit> Kagitlar);

/// <summary>
/// Sınav analiz raporunun yaşam döngüsü (taslak → bölüm başkanlığına gönderildi → incelendi / revizyon istendi),
/// genel değerlendirme metni ve rapora eklenecek yüksek / orta / düşük başarılı örnek kâğıtlar.
/// </summary>
public class RaporServisi(AppDbContext db, IslemKaydiServisi islemKaydi)
{
    public async Task<IslemSonucu> GonderAsync(int sinavId, int yapanId)
    {
        var s = await db.Sinavlar.Include(x => x.DersAcilis).ThenInclude(a => a.Ders).FirstOrDefaultAsync(x => x.Id == sinavId);
        if (s == null) return IslemSonucu.Hata("Sınav bulunamadı.");
        if (s.Durum != SinavDurumu.Tamamlandi) return IslemSonucu.Hata("Rapor gönderilmeden önce sınavın bütün adımları (öğrenme çıktısı eşleştirmesi dahil) tamamlanmalı.");
        if (s.RaporDurumu is RaporDurumu.Gonderildi or RaporDurumu.Incelendi) return IslemSonucu.Hata("Rapor zaten gönderilmiş.");
        if (string.IsNullOrWhiteSpace(s.GenelDegerlendirme))
            return IslemSonucu.Hata("Göndermeden önce sınavın genel değerlendirmesini yazın (yapay zekâ taslağından başlayabilirsiniz).");

        var eski = s.RaporDurumu;
        s.RaporDurumu = RaporDurumu.Gonderildi;
        s.RaporGonderimTarihi = DateTime.Now;
        s.RaporGonderenId = yapanId;
        islemKaydi.Ekle(yapanId, "Rapor bölüm başkanlığına gönderildi", $"Sınav #{sinavId} {s.DersAcilis.Ders.Kod} {s.Tur}", s.DersAcilisId,
            Ad(eski), Ad(RaporDurumu.Gonderildi));
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam("Rapor bölüm başkanlığına gönderildi. Bölüm başkanı artık bu sınavın sonuçlarını ve analizini görebilir.");
    }

    /// <summary>Henüz incelenmemiş raporu geri çeker (taslağa döner, bölüm başkanı göremez).</summary>
    public async Task<IslemSonucu> GeriCekAsync(int sinavId, int yapanId)
    {
        var s = await db.Sinavlar.FindAsync(sinavId);
        if (s == null) return IslemSonucu.Hata("Sınav bulunamadı.");
        // İncelenmiş rapor da geri çekilebilir (ör. not itirazı); yeniden gönderilince bölüm başkanı tekrar inceler.
        if (s.RaporDurumu is not (RaporDurumu.Gonderildi or RaporDurumu.Incelendi))
            return IslemSonucu.Hata("Yalnızca gönderilmiş rapor geri çekilebilir.");
        var onceki = s.RaporDurumu;
        s.RaporDurumu = RaporDurumu.Taslak;
        islemKaydi.Ekle(yapanId, "Rapor geri çekildi", $"Sınav #{sinavId}", s.DersAcilisId, Ad(onceki), Ad(RaporDurumu.Taslak));
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam("Rapor geri çekildi; sınavı artık düzenleyebilirsiniz. Yeniden gönderene kadar bölüm başkanı göremez.");
    }

    /// <summary>Bölüm başkanının kararı: incelendi ya da revizyon istendi (gerekçeyle).</summary>
    public async Task<IslemSonucu> KararAsync(int sinavId, bool revizyon, string? not, int yapanId)
    {
        var s = await db.Sinavlar.FindAsync(sinavId);
        if (s == null) return IslemSonucu.Hata("Sınav bulunamadı.");
        if (s.RaporDurumu != RaporDurumu.Gonderildi) return IslemSonucu.Hata("Bu rapor inceleme beklemiyor.");
        if (revizyon && string.IsNullOrWhiteSpace(not)) return IslemSonucu.Hata("Revizyon isterken neyin düzeltilmesi gerektiğini yazın.");

        s.RaporDurumu = revizyon ? RaporDurumu.RevizyonIstendi : RaporDurumu.Incelendi;
        s.RaporBaskanNotu = string.IsNullOrWhiteSpace(not) ? null : not.Trim();
        s.RaporKararTarihi = DateTime.Now;
        islemKaydi.Ekle(yapanId, revizyon ? "Rapor için revizyon istendi" : "Rapor incelendi", $"Sınav #{sinavId}", s.DersAcilisId,
            Ad(RaporDurumu.Gonderildi), $"{Ad(s.RaporDurumu)}{(s.RaporBaskanNotu != null ? ": " + s.RaporBaskanNotu : "")}");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam(revizyon ? "Revizyon isteği öğretim elemanına iletildi." : "Rapor incelendi olarak işaretlendi.");
    }

    public async Task<IslemSonucu> GenelDegerlendirmeKaydetAsync(int sinavId, string? metin, bool yapayZeka, int yapanId)
    {
        var s = await db.Sinavlar.FindAsync(sinavId);
        if (s == null) return IslemSonucu.Hata("Sınav bulunamadı.");
        if (s.RaporDurumu is RaporDurumu.Gonderildi or RaporDurumu.Incelendi)
            return IslemSonucu.Hata("Gönderilmiş raporun değerlendirmesi değiştirilemez. Önce raporu geri çekin.");
        metin = string.IsNullOrWhiteSpace(metin) ? null : metin.Trim();
        if (metin is { Length: > 8000 }) return IslemSonucu.Hata("Genel değerlendirme en fazla 8000 karakter olabilir.");

        var eski = s.GenelDegerlendirme;
        s.GenelDegerlendirme = metin;
        // Öğretim elemanı yapay zekâ taslağını düzenleyip kaydettiğinde de kaynak bilgisi korunur.
        s.GenelDegerlendirmeYapayZeka = yapayZeka || (s.GenelDegerlendirmeYapayZeka && metin != null);
        islemKaydi.Ekle(yapanId, yapayZeka ? "Genel değerlendirme yapay zekâyla taslaklandı" : "Genel değerlendirme kaydedildi",
            $"Sınav #{sinavId}", s.DersAcilisId, eski, metin);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam("Genel değerlendirme kaydedildi.");
    }

    /// <summary>
    /// Toplam puana göre sıralı katılanlardan: yüksek grup (üst %27) en yüksek <paramref name="ust"/>, düşük grup (alt %27)
    /// en düşük <paramref name="alt"/>, orta grup medyana en yakın <paramref name="orta"/> öğrenci. Öğretim elemanı sayıları seçer.
    /// </summary>
    public async Task<List<OrnekKagitGrubu>> OrnekKagitlarAsync(int sinavId, int ust, int orta, int alt)
    {
        var sinav = await db.Sinavlar.AsNoTracking().Include(s => s.Sorular).Include(s => s.CevapAnahtarlari)
            .FirstOrDefaultAsync(s => s.Id == sinavId);
        if (sinav == null) return [];
        var cs = sinav.SoruTipi == SoruTipi.CoktanSecmeli;
        var anahtar = sinav.CevapAnahtarlari.FirstOrDefault(a => a.Kitapcik == "A")?.Cevaplar;
        var sorular = sinav.Sorular.OrderBy(s => s.No).ToList();

        var sonuclar = await db.SinavSonuclari.AsNoTracking()
            .Where(r => r.SinavId == sinavId && !r.Girmedi)
            .Select(r => new KagitSatiri(r.Ogrenci.Numara, r.Ogrenci.AdSoyad, r.DuzeltilmisPuan ?? r.HesaplananPuan,
                r.SoruPuanlari.Select(p => new PuanSatiri(p.Soru.No, p.Puan, p.Cevap)).ToList()))
            .ToListAsync();
        var sirali = sonuclar.OrderByDescending(r => r.Toplam).ThenBy(r => r.Numara).ToList();
        if (sirali.Count == 0) return [];

        OrnekKagit Kagit(KagitSatiri r)
        {
            var puanlar = r.Puanlar.ToDictionary(p => p.No);
            var liste = sorular.Select(s =>
            {
                puanlar.TryGetValue(s.No, out var p);
                var dogru = cs && anahtar != null && s.No <= anahtar.Length ? anahtar[s.No - 1].ToString() : null;
                string? cevap = p?.Cevap is string c && c.Trim().Length > 0 ? c.Trim() : null;
                return new OrnekSoru(s.No, p?.Puan ?? 0m, s.MaxPuan, cevap, dogru, s.Iptal);
            }).ToList();
            var gecerli = liste.Where(x => !x.Iptal).ToList();
            return new OrnekKagit(r.Numara, r.AdSoyad, r.Toplam,
                gecerli.Count(x => x.MaxPuan > 0 && x.Puan >= x.MaxPuan),
                gecerli.Count(x => x.Puan < x.MaxPuan && (!cs || x.Cevap != null)),
                cs ? gecerli.Count(x => x.Cevap == null) : 0,
                liste);
        }

        var n27 = Math.Max(1, (int)Math.Round(sirali.Count * 0.27, MidpointRounding.AwayFromZero));
        var ustGrup = sirali.Take(n27).ToList();
        var altGrup = sirali.TakeLast(n27).Reverse().ToList();
        var ortaGrup = sirali.Skip(n27).Take(Math.Max(0, sirali.Count - 2 * n27)).ToList();
        var medyan = sirali[sirali.Count / 2].Toplam;

        return
        [
            new("Yüksek", $"Üst %27 ({ustGrup.Count} öğrenci) içinden en yüksek puanlılar", ustGrup.Take(Math.Max(0, ust)).Select(Kagit).ToList()),
            new("Orta", $"Orta grup ({ortaGrup.Count} öğrenci) içinden medyana ({medyan:0.#}) en yakınlar",
                ortaGrup.OrderBy(r => Math.Abs(r.Toplam - medyan)).Take(Math.Max(0, orta)).OrderByDescending(r => r.Toplam).Select(Kagit).ToList()),
            new("Düşük", $"Alt %27 ({altGrup.Count} öğrenci) içinden en düşük puanlılar", altGrup.Take(Math.Max(0, alt)).Select(Kagit).ToList())
        ];
    }

    private static string Ad(RaporDurumu d) => d switch
    {
        RaporDurumu.Gonderildi => "Gönderildi",
        RaporDurumu.RevizyonIstendi => "Revizyon istendi",
        RaporDurumu.Incelendi => "İncelendi",
        _ => "Taslak"
    };

    private record PuanSatiri(int No, decimal Puan, string? Cevap);
    private record KagitSatiri(string Numara, string AdSoyad, decimal Toplam, List<PuanSatiri> Puanlar);
}
