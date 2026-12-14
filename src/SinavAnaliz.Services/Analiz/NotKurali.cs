using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;

namespace SinavAnaliz.Services.Analiz;

/// <summary>Bir dersin dönem sonu hesabında kullanılan dekanlık kuralları.</summary>
public record NotKurali(int VizeYuzdesi, int FinalYuzdesi, int CiktiBasariEsigi, int EnFazlaBonus, List<HarfAraligi> Araliklar);

/// <summary>
/// Dekanlığın not kuralı değişikliği yalnızca açık dönemdeki kesinleşmemiş dersleri etkiler. Ders kesinleştirildiğinde ya
/// da dönem kapatıldığında o anki kural derse sabitlenir; sonraki değişiklikler eski notları ve raporları değiştirmez.
/// </summary>
public static class NotKurallari
{
    public static async Task<NotKurali> GuncelAsync(AppDbContext db)
    {
        var ayar = await db.NotlandirmaAyarlari.AsNoTracking().FirstOrDefaultAsync() ?? new NotlandirmaAyari();
        var araliklar = await db.HarfNotuAraliklari.AsNoTracking().OrderByDescending(a => a.AltSinir)
            .Select(a => new HarfAraligi(a.Harf, a.AltSinir, a.UstSinir, a.Katsayi)).ToListAsync();
        return new NotKurali(ayar.VizeYuzdesi, ayar.FinalYuzdesi, ayar.CiktiBasariEsigi, ayar.EnFazlaBonus, araliklar);
    }

    /// <summary>Dersin sabitlenmiş kuralı; yoksa güncel kural.</summary>
    public static async Task<NotKurali> DersIcinAsync(AppDbContext db, int acilisId)
    {
        var anlik = await db.DersAcilislari.AsNoTracking().Where(a => a.Id == acilisId).Select(a => a.NotKuraliAnligi).FirstOrDefaultAsync();
        return Coz(anlik) ?? await GuncelAsync(db);
    }

    /// <summary>Henüz sabitlenmemişse güncel kuralı derse yazar (kaydetmek çağırana kalır).</summary>
    public static async Task SabitleAsync(AppDbContext db, IEnumerable<DersAcilis> acilislar)
    {
        string? metin = null;
        foreach (var a in acilislar.Where(a => a.NotKuraliAnligi == null))
            a.NotKuraliAnligi = metin ??= JsonSerializer.Serialize(await GuncelAsync(db));
    }

    /// <summary>Kesinleşmiş ya da kapalı dönemdeki, kuralı henüz sabitlenmemiş dersleri sabitler (eski kayıtlar için, açılışta).</summary>
    public static async Task EksikleriSabitleAsync(AppDbContext db)
    {
        var eksik = await db.DersAcilislari
            .Where(a => a.NotKuraliAnligi == null && (a.KesinlesmeTarihi != null || a.Donem.KapanisTarihi != null)).ToListAsync();
        if (eksik.Count == 0) return;
        await SabitleAsync(db, eksik);
        await db.SaveChangesAsync();
    }

    private static NotKurali? Coz(string? metin)
    {
        if (string.IsNullOrEmpty(metin)) return null;
        try { return JsonSerializer.Deserialize<NotKurali>(metin); }
        catch (JsonException) { return null; }
    }
}
