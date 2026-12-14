using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services;
using SinavAnaliz.Services.Dosya;
using SinavAnaliz.Services.Sinavlar;

namespace SinavAnaliz.Tests;

public class SinavTipiTestleri
{
    private static (AppDbContext Db, SinavServisi Servis) Kur()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var kayit = new IslemKaydiServisi(db);
        return (db, new SinavServisi(db, new OptikFormServisi(db, kayit), kayit));
    }

    private static Sinav Taslak() => new() { DersAcilisId = 1, Tur = SinavTuru.Butunleme, SoruTipi = SoruTipi.CoktanSecmeli, OlusturanId = 1 };

    [Fact]
    public async Task VeriYokkenTipDegisir()
    {
        var (db, servis) = Kur();
        var sinav = Taslak();
        db.Sinavlar.Add(sinav);
        await db.SaveChangesAsync();

        Assert.True((await servis.TipDegistirAsync(sinav.Id, 1)).Basarili);
        Assert.Equal(SoruTipi.AcikUclu, (await db.Sinavlar.FindAsync(sinav.Id))!.SoruTipi);
    }

    [Fact]
    public async Task OptikYuklenmisseTipDegismez()
    {
        var (db, servis) = Kur();
        var sinav = Taslak();
        sinav.OptikDosyaIcerigi = "000000000...";
        sinav.Durum = SinavDurumu.CevapAnahtari;
        db.Sinavlar.Add(sinav);
        await db.SaveChangesAsync();

        Assert.False((await servis.TipDegistirAsync(sinav.Id, 1)).Basarili);
        Assert.Equal(SoruTipi.CoktanSecmeli, (await db.Sinavlar.FindAsync(sinav.Id))!.SoruTipi);
    }
}
