using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Services.Analiz;

public record BilesenOzeti(int Id, DegerlendirmeGrubu Grup, string Ad, int Agirlik);

/// <param name="VizeGrupIci">Ara sınavın ara sınav grubu içindeki ağırlığı.</param>
/// <param name="GrupYuzdeleri">Dekanlığın belirlediği grup katkıları (yarıyıl içi %, yarıyıl sonu %).</param>
public record BilesenYapisi(int VizeGrupIci, int FinalGrupIci, List<BilesenOzeti> Bilesenler, int VizeYuzdesi, int FinalYuzdesi, int EnFazlaBonus)
{
    public int AraToplam => VizeGrupIci + Bilesenler.Where(b => b.Grup == DegerlendirmeGrubu.AraSinav).Sum(b => b.Agirlik);
    public int FinalToplam => FinalGrupIci + Bilesenler.Where(b => b.Grup == DegerlendirmeGrubu.Final).Sum(b => b.Agirlik);
    public bool Gecerli => AraToplam == 100 && FinalToplam == 100;
}

/// <summary>
/// Dersin değerlendirme bileşenleri (hocanın 7. maddesi). Ara sınav ve yarıyıl sonu grubunun içinde sınavın ağırlığı ile
/// proje / ödev / kısa sınav ağırlıkları öğretim elemanınca tanımlanır; toplam her grupta %100 olmalıdır. Grupların
/// başarı notuna katkısı (%40 / %60) dekanlıktan gelir ve buradan değiştirilemez. Bonus ayrı bir ek puandır.
/// </summary>
public class NotBileseniServisi(AppDbContext db, IslemKaydiServisi islemKaydi)
{
    public async Task<BilesenYapisi> YapiAsync(int acilisId)
    {
        var a = await db.DersAcilislari.AsNoTracking().Where(x => x.Id == acilisId)
            .Select(x => new { x.VizeGrupIciAgirlik, x.FinalGrupIciAgirlik }).FirstAsync();
        var ayar = await NotKurallari.DersIcinAsync(db, acilisId);
        var bilesenler = await db.NotBilesenleri.AsNoTracking().Where(b => b.DersAcilisId == acilisId)
            .OrderBy(b => b.Grup).ThenBy(b => b.Id).Select(b => new BilesenOzeti(b.Id, b.Grup, b.Ad, b.Agirlik)).ToListAsync();
        return new BilesenYapisi(a.VizeGrupIciAgirlik, a.FinalGrupIciAgirlik, bilesenler, ayar.VizeYuzdesi, ayar.FinalYuzdesi, ayar.EnFazlaBonus);
    }

    public async Task<IslemSonucu> EkleAsync(int acilisId, DegerlendirmeGrubu grup, string? ad, int agirlik, int yapanId)
    {
        ad = ad?.Trim();
        if (string.IsNullOrEmpty(ad)) return IslemSonucu.Hata("Bileşenin adını yazın (ör. Proje, Ödev, Kısa sınav).");
        if (agirlik is < 1 or > 99) return IslemSonucu.Hata("Ağırlık 1–99 arasında olmalı.");
        if (!Enum.IsDefined(grup)) return IslemSonucu.Hata("Grup seçin.");
        if (await db.NotBilesenleri.AnyAsync(b => b.DersAcilisId == acilisId && b.Ad == ad)) return IslemSonucu.Hata("Bu adla bir bileşen zaten var.");

        db.NotBilesenleri.Add(new NotBileseni { DersAcilisId = acilisId, Grup = grup, Ad = ad, Agirlik = agirlik });
        // Yeni bileşenin ağırlığı sınavdan düşülür; böylece grup toplamı %100 kalır (öğretim elemanı sonra dağıtır).
        var acilis = await db.DersAcilislari.FirstAsync(a => a.Id == acilisId);
        if (grup == DegerlendirmeGrubu.AraSinav) acilis.VizeGrupIciAgirlik = Math.Max(0, acilis.VizeGrupIciAgirlik - agirlik);
        else acilis.FinalGrupIciAgirlik = Math.Max(0, acilis.FinalGrupIciAgirlik - agirlik);
        islemKaydi.Ekle(yapanId, "Not bileşeni eklendi", $"Açılış #{acilisId}: {ad} (%{agirlik}, {grup})");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam($"{ad} eklendi; ağırlığı sınavın grup içi payından düşüldü. Gerekirse ağırlıkları düzenleyin.");
    }

    public async Task<IslemSonucu> SilAsync(int bilesenId, int yapanId)
    {
        var b = await db.NotBilesenleri.Include(x => x.DersAcilis).FirstOrDefaultAsync(x => x.Id == bilesenId);
        if (b == null) return IslemSonucu.Hata("Bileşen bulunamadı.");
        if (b.Grup == DegerlendirmeGrubu.AraSinav) b.DersAcilis.VizeGrupIciAgirlik += b.Agirlik;
        else b.DersAcilis.FinalGrupIciAgirlik += b.Agirlik;
        db.NotBilesenleri.Remove(b);
        islemKaydi.Ekle(yapanId, "Not bileşeni silindi", $"Açılış #{b.DersAcilisId}: {b.Ad}", b.DersAcilisId, $"%{b.Agirlik}");
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam($"{b.Ad} silindi; ağırlığı sınava geri eklendi.");
    }

    /// <summary>Grup içi ağırlıkları kaydeder. Toplam her grupta %100 değilse kaydetmez.</summary>
    public async Task<IslemSonucu> AgirliklariKaydetAsync(int acilisId, int vizeGrupIci, int finalGrupIci, IReadOnlyDictionary<int, int> bilesenAgirliklari, int yapanId)
    {
        var acilis = await db.DersAcilislari.FirstAsync(a => a.Id == acilisId);
        var bilesenler = await db.NotBilesenleri.Where(b => b.DersAcilisId == acilisId).ToListAsync();
        foreach (var b in bilesenler)
            if (bilesenAgirliklari.TryGetValue(b.Id, out var w)) b.Agirlik = w;
        if (bilesenler.Any(b => b.Agirlik is < 1 or > 99) || vizeGrupIci is < 0 or > 100 || finalGrupIci is < 0 or > 100)
            return IslemSonucu.Hata("Ağırlıklar 0–100 arasında olmalı (bileşenler en az %1).");

        var ara = vizeGrupIci + bilesenler.Where(b => b.Grup == DegerlendirmeGrubu.AraSinav).Sum(b => b.Agirlik);
        var fin = finalGrupIci + bilesenler.Where(b => b.Grup == DegerlendirmeGrubu.Final).Sum(b => b.Agirlik);
        if (ara != 100 || fin != 100)
            return IslemSonucu.Hata($"Her grubun içindeki ağırlıkların toplamı %100 olmalı (ara sınav grubu: %{ara}, yarıyıl sonu grubu: %{fin}).");

        var eski = $"Vize %{acilis.VizeGrupIciAgirlik}, Final %{acilis.FinalGrupIciAgirlik}";
        acilis.VizeGrupIciAgirlik = vizeGrupIci;
        acilis.FinalGrupIciAgirlik = finalGrupIci;
        islemKaydi.Ekle(yapanId, "Not bileşeni ağırlıkları güncellendi", $"Açılış #{acilisId}", acilisId, eski,
            $"Vize %{vizeGrupIci}, Final %{finalGrupIci}" + string.Concat(bilesenler.Select(b => $", {b.Ad} %{b.Agirlik}")));
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam("Ağırlıklar kaydedildi.");
    }

    /// <summary>Bileşen puanlarını ve bonusları birlikte kaydeder. Boş bırakılan puan silinir (0 sayılır).</summary>
    public async Task<IslemSonucu> PuanlariKaydetAsync(int acilisId, IReadOnlyDictionary<(int BilesenId, int OgrenciId), decimal?> puanlar,
        IReadOnlyDictionary<int, decimal?> bonuslar, int yapanId)
    {
        var yapi = await YapiAsync(acilisId);
        var bilesenIdleri = yapi.Bilesenler.Select(b => b.Id).ToHashSet();
        var ogrenciler = (await db.DersKayitlari.Where(k => k.DersAcilisId == acilisId).Select(k => k.OgrenciId).ToListAsync()).ToHashSet();

        if (puanlar.Values.Any(p => p is < 0 or > 100)) return IslemSonucu.Hata("Bileşen puanları 0–100 arasında olmalı.");
        if (bonuslar.Values.Any(p => p < 0 || p > yapi.EnFazlaBonus))
            return IslemSonucu.Hata($"Bonus en fazla {yapi.EnFazlaBonus} puan olabilir (dekanlık kuralı).");

        var mevcut = await db.BilesenPuanlari.Where(p => bilesenIdleri.Contains(p.NotBileseniId)).ToListAsync();
        var numaralar = await db.Ogrenciler.Where(o => ogrenciler.Contains(o.Id)).ToDictionaryAsync(o => o.Id, o => o.Numara);
        var adlar = yapi.Bilesenler.ToDictionary(b => b.Id, b => b.Ad);
        // İşlem kaydı için her değişikliğin önceki ve yeni değeri: "221103001 · Proje: 70" → "221103001 · Proje: 85".
        var eskiler = new List<string>();
        var yeniler = new List<string>();
        void Degisti(int oid, string alan, decimal? eski, decimal? yeni)
        {
            var kim = numaralar.GetValueOrDefault(oid, $"#{oid}");
            eskiler.Add($"{kim} · {alan}: {eski?.ToString("0.##") ?? "—"}");
            yeniler.Add($"{kim} · {alan}: {yeni?.ToString("0.##") ?? "—"}");
        }

        foreach (var ((bid, oid), puan) in puanlar)
        {
            if (!bilesenIdleri.Contains(bid) || !ogrenciler.Contains(oid)) continue;
            var k = mevcut.FirstOrDefault(p => p.NotBileseniId == bid && p.OgrenciId == oid);
            if (puan == null) { if (k != null) { Degisti(oid, adlar[bid], k.Puan, null); db.BilesenPuanlari.Remove(k); } }
            else if (k == null) { Degisti(oid, adlar[bid], null, puan); db.BilesenPuanlari.Add(new BilesenPuani { NotBileseniId = bid, OgrenciId = oid, Puan = puan.Value }); }
            else if (k.Puan != puan) { Degisti(oid, adlar[bid], k.Puan, puan); k.Puan = puan.Value; }
        }

        var mevcutBonus = await db.BonusPuanlari.Where(b => b.DersAcilisId == acilisId).ToListAsync();
        foreach (var (oid, puan) in bonuslar)
        {
            if (!ogrenciler.Contains(oid)) continue;
            var k = mevcutBonus.FirstOrDefault(b => b.OgrenciId == oid);
            if (puan is null or 0) { if (k != null) { Degisti(oid, "Bonus", k.Puan, null); db.BonusPuanlari.Remove(k); } }
            else if (k == null) { Degisti(oid, "Bonus", null, puan); db.BonusPuanlari.Add(new BonusPuani { DersAcilisId = acilisId, OgrenciId = oid, Puan = puan.Value }); }
            else if (k.Puan != puan) { Degisti(oid, "Bonus", k.Puan, puan); k.Puan = puan.Value; }
        }

        var degisen = eskiler.Count;
        if (degisen == 0) return IslemSonucu.Tamam("Değişiklik yok.");
        islemKaydi.Ekle(yapanId, "Bileşen puanları ve bonuslar kaydedildi", $"Açılış #{acilisId}: {degisen} değişiklik", acilisId,
            string.Join("\n", eskiler), string.Join("\n", yeniler));
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam($"Puanlar kaydedildi ({degisen} değişiklik).");
    }
}
