using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services;
using SinavAnaliz.Services.Sinavlar;

namespace SinavAnaliz.Tests;

/// <summary>Kullanımdan kaldırılan öğrenme çıktısı: eski eşleşmeler durur, yenisi yapılamaz, silme engellenir.</summary>
public class CiktiKaldirmaTestleri
{
    private static async Task<(AppDbContext Db, OgrenmeCiktisiServisi Servis)> HazirlaAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.OgrenmeCiktilari.AddRange(
            new OgrenmeCiktisi { Id = 1, DersAcilisId = 1, SiraNo = 1, Aciklama = "Kullanılan" },
            new OgrenmeCiktisi { Id = 2, DersAcilisId = 1, SiraNo = 2, Aciklama = "Boş" });
        db.Sinavlar.Add(new Sinav
        {
            Id = 1, DersAcilisId = 1, Durum = SinavDurumu.Tamamlandi,
            Sorular = [new Soru { Id = 1, No = 1, Eslesmeler = [new SoruCiktiEslesme { OgrenmeCiktisiId = 1 }] }, new Soru { Id = 2, No = 2 }]
        });
        await db.SaveChangesAsync();
        return (db, new OgrenmeCiktisiServisi(db, new IslemKaydiServisi(db)));
    }

    [Fact]
    public async Task EslesmisCiktiSilinmezEslesmemisSilinir()
    {
        var (db, servis) = await HazirlaAsync();
        await using var _ = db;

        Assert.False((await servis.SilAsync(1, 1)).Basarili);
        Assert.True((await servis.SilAsync(2, 1)).Basarili);
        Assert.Equal(1, await db.SoruCiktiEslesmeleri.CountAsync());
    }

    [Fact]
    public async Task KaldirilanCiktininEskiEslesmesiKalirYenisiYapilamaz()
    {
        var (db, servis) = await HazirlaAsync();
        await using var _ = db;

        Assert.True((await servis.KullanimdanKaldirAsync(1, kaldir: true, 1)).Basarili);
        Assert.False((await servis.SiralaAsync(1, [2, 1], 1)).Basarili);   // kaldırılan çıktı sıralamaya giremez

        // 1. soru eşleşmesini korur, 2. soruya kaldırılan çıktı bağlanmak isteniyor.
        await servis.SoruEslesmeleriniKaydetAsync(1, new Dictionary<int, IReadOnlyCollection<int>> { [1] = [1], [2] = [1, 2] }, 1);

        var eslesmeler = await db.SoruCiktiEslesmeleri.Select(e => new { e.Soru.No, e.OgrenmeCiktisiId }).OrderBy(e => e.No).ThenBy(e => e.OgrenmeCiktisiId).ToListAsync();
        Assert.Equal([new { No = 1, OgrenmeCiktisiId = 1 }, new { No = 2, OgrenmeCiktisiId = 2 }], eslesmeler);

        Assert.True((await servis.KullanimdanKaldirAsync(1, kaldir: false, 1)).Basarili);
        Assert.Null((await db.OgrenmeCiktilari.FindAsync(1))!.KaldirilmaTarihi);
    }

    [Fact]
    public async Task SonrakiDonemeKaldirilanKopyalanmaz()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Donemler.AddRange(new Donem { Id = 1, AkademikYil = "2025-2026", Yariyil = Yariyil.Guz }, new Donem { Id = 2, AkademikYil = "2026-2027", Yariyil = Yariyil.Guz });
        db.DersAcilislari.AddRange(new DersAcilis { Id = 1, DersId = 1, DonemId = 1 }, new DersAcilis { Id = 2, DersId = 1, DonemId = 2 });
        db.OgrenmeCiktilari.AddRange(
            new OgrenmeCiktisi { DersAcilisId = 1, SiraNo = 1, Aciklama = "Eski", KaldirilmaTarihi = DateTime.Now },
            new OgrenmeCiktisi { DersAcilisId = 1, SiraNo = 2, Aciklama = "Güncel" });
        await db.SaveChangesAsync();
        var servis = new OgrenmeCiktisiServisi(db, new IslemKaydiServisi(db));

        Assert.True((await servis.OncekiDonemdenKopyalaAsync(2, 1)).Basarili);

        var kopya = await db.OgrenmeCiktilari.Where(c => c.DersAcilisId == 2).Select(c => new { c.SiraNo, c.Aciklama }).ToListAsync();
        Assert.Equal([new { SiraNo = 1, Aciklama = "Güncel" }], kopya);
    }
}
