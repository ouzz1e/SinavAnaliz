using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;

namespace SinavAnaliz.Services.Yonetim;

public record HarfAraligiGirdisi(int Id, string Harf, int AltSinir, decimal Katsayi);

/// <summary>
/// Dekanlığın belirlediği merkezi not kuralları: yarıyıl içi / yarıyıl sonu katkıları, öğrenme çıktısı başarı eşiği,
/// bonus sınırı ve harf notu aralıkları. Bütün bölümlerin derslerinde dönem sonu hesabı bu kurallarla yapılır;
/// kesinleşmiş (OBİS'e verilmiş) derslerin notları değişmez.
/// </summary>
public class NotKurallariServisi(AppDbContext db, IslemKaydiServisi islemKaydi)
{
    public async Task<NotlandirmaAyari> AyarAsync() =>
        await db.NotlandirmaAyarlari.FirstOrDefaultAsync() ?? new NotlandirmaAyari();

    public async Task<IslemSonucu> KaydetAsync(int vize, int final, int esik, int bonus, IReadOnlyList<HarfAraligiGirdisi> araliklar, int yapanId)
    {
        if (vize < 0 || final < 0 || vize + final != 100) return IslemSonucu.Hata("Yarıyıl içi ve yarıyıl sonu katkılarının toplamı %100 olmalı.");
        if (esik is < 1 or > 100) return IslemSonucu.Hata("Öğrenme çıktısı eşiği 1–100 arasında olmalı.");
        if (bonus is < 0 or > 30) return IslemSonucu.Hata("Bonus sınırı 0–30 puan arasında olmalı.");

        var sirali = araliklar.OrderByDescending(a => a.AltSinir).ToList();
        if (sirali.Count == 0 || sirali[^1].AltSinir != 0) return IslemSonucu.Hata("En düşük harf notunun alt sınırı 0 olmalı.");
        if (sirali.Select(a => a.AltSinir).Distinct().Count() != sirali.Count) return IslemSonucu.Hata("İki harf notunun alt sınırı aynı olamaz.");
        if (sirali.Any(a => a.AltSinir is < 0 or > 100)) return IslemSonucu.Hata("Alt sınırlar 0–100 arasında olmalı.");
        for (var i = 1; i < sirali.Count; i++)
            if (sirali[i].Katsayi > sirali[i - 1].Katsayi) return IslemSonucu.Hata("Daha düşük harf notunun katsayısı daha yüksek olamaz.");

        var ayar = await db.NotlandirmaAyarlari.FirstOrDefaultAsync();
        if (ayar == null) db.NotlandirmaAyarlari.Add(ayar = new NotlandirmaAyari());
        var eski = $"YİÇ %{ayar.VizeYuzdesi}, YS %{ayar.FinalYuzdesi}, ÖÇ eşiği %{ayar.CiktiBasariEsigi}, bonus ≤{ayar.EnFazlaBonus}";
        (ayar.VizeYuzdesi, ayar.FinalYuzdesi, ayar.CiktiBasariEsigi, ayar.EnFazlaBonus) = (vize, final, esik, bonus);
        ayar.GuncellemeTarihi = DateTime.Now;
        ayar.GuncelleyenId = yapanId;

        var mevcut = await db.HarfNotuAraliklari.ToListAsync();
        var eskiHarfler = string.Join(" ", mevcut.OrderByDescending(a => a.AltSinir).Select(a => $"{a.Harf}≥{a.AltSinir}"));
        for (var i = 0; i < sirali.Count; i++)
        {
            var g = sirali[i];
            var a = mevcut.FirstOrDefault(x => x.Id == g.Id);
            if (a == null) continue;
            a.AltSinir = g.AltSinir;
            a.UstSinir = i == 0 ? 100 : sirali[i - 1].AltSinir - 1;
            a.Katsayi = g.Katsayi;
        }

        islemKaydi.Ekle(yapanId, "Not kuralları güncellendi", "Fakülte geneli",
            eski: $"{eski}; {eskiHarfler}",
            yeni: $"YİÇ %{vize}, YS %{final}, ÖÇ eşiği %{esik}, bonus ≤{bonus}; {string.Join(" ", sirali.Select(a => $"{a.Harf}≥{a.AltSinir}"))}");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam("Not kuralları kaydedildi. Kesinleşmemiş bütün derslerin dönem sonu hesabı yeni kurallarla yapılır.");
    }
}
