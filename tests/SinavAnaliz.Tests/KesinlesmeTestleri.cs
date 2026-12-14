using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services.Analiz;
using SinavAnaliz.Services;
using SinavAnaliz.Services.Yetki;

namespace SinavAnaliz.Tests;

public class KesinlesmeTestleri
{
    private static AppDbContext YeniDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static ClaimsPrincipal Kullanici(int id) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id.ToString())], "test"));

    [Fact]
    public async Task KesinlesenDersteEgitmenYazamazAmaEgitmenSayilir()
    {
        await using var db = YeniDb();
        db.DersAcilislari.Add(new DersAcilis { Id = 1, DersId = 1, DonemId = 1 });
        db.DersEgitmenleri.Add(new DersEgitmen { DersAcilisId = 1, KullaniciId = 5 });
        await db.SaveChangesAsync();
        var yetki = new YetkiServisi(db);
        var hoca = Kullanici(5);

        Assert.True(await yetki.DegistirebilirMiAsync(hoca, 1));

        (await db.DersAcilislari.FindAsync(1))!.KesinlesmeTarihi = DateTime.Now;
        await db.SaveChangesAsync();

        Assert.False(await yetki.DegistirebilirMiAsync(hoca, 1));
        Assert.True(await yetki.EgitmenMiAsync(hoca, 1));
    }

    /// <summary>
    /// Yardımcı, sorumluyla aynı sınav ve değerlendirme işlemlerini yapar; dönem sonunu kesinleştirmek de dahil
    /// (DonemSonuController.Kesinlestir eğitmen kontrolü). Yardımcı atamak sorumlunun, kilit açmak bölüm başkanınındır.
    /// </summary>
    [Fact]
    public async Task Yardimci_kesinlestirebilir_ama_yardimci_atayamaz_ve_baska_derse_erisemez()
    {
        await using var db = YeniDb();
        db.DersAcilislari.AddRange(new DersAcilis { Id = 1, DersId = 1, DonemId = 1 }, new DersAcilis { Id = 2, DersId = 2, DonemId = 1 });
        db.DersEgitmenleri.AddRange(
            new DersEgitmen { DersAcilisId = 1, KullaniciId = 5 },
            new DersEgitmen { DersAcilisId = 1, KullaniciId = 6, Yardimci = true },
            new DersEgitmen { DersAcilisId = 2, KullaniciId = 7 });
        await db.SaveChangesAsync();
        var yetki = new YetkiServisi(db);
        var yardimci = Kullanici(6);

        Assert.True(await yetki.EgitmenMiAsync(yardimci, 1));          // kesinleştirme, OBİS aktarımı
        Assert.True(await yetki.DegistirebilirMiAsync(yardimci, 1));   // sınav, puan, ÖÇ, rapor
        Assert.False(await yetki.SorumluMuAsync(yardimci, 1));         // yardımcı atayamaz
        Assert.False(await yetki.KilitAcabilirMiAsync(yardimci, 1));   // kilidi bölüm başkanı açar
        Assert.False(await yetki.EgitmenMiAsync(yardimci, 2));         // başka derse erişemez
        Assert.False(await yetki.GorebilirMiAsync(yardimci, 2));
    }

    [Fact]
    public async Task DekanlikKuralDegisikligi_SabitlenmisDersiEtkilemez()
    {
        await using var db = YeniDb();
        db.Donemler.Add(new Donem { Id = 1, AkademikYil = "2025-2026", Yariyil = Yariyil.Guz });
        db.NotlandirmaAyarlari.Add(new NotlandirmaAyari { VizeYuzdesi = 40, FinalYuzdesi = 60, CiktiBasariEsigi = 60 });
        db.HarfNotuAraliklari.Add(new HarfNotuAraligi { Harf = "AA", AltSinir = 90, UstSinir = 100, Katsayi = 4 });
        db.DersAcilislari.AddRange(new DersAcilis { Id = 1, DersId = 1, DonemId = 1 }, new DersAcilis { Id = 2, DersId = 1, DonemId = 1 });
        await db.SaveChangesAsync();

        await NotKurallari.SabitleAsync(db, [(await db.DersAcilislari.FindAsync(1))!]);
        await db.SaveChangesAsync();

        var ayar = await db.NotlandirmaAyarlari.FirstAsync();
        ayar.VizeYuzdesi = 30; ayar.FinalYuzdesi = 70; ayar.CiktiBasariEsigi = 50;
        (await db.HarfNotuAraliklari.FirstAsync()).AltSinir = 85;
        await db.SaveChangesAsync();

        var sabit = await NotKurallari.DersIcinAsync(db, 1);
        Assert.Equal((40, 60, 60, 90), (sabit.VizeYuzdesi, sabit.FinalYuzdesi, sabit.CiktiBasariEsigi, sabit.Araliklar[0].Alt));
        var guncel = await NotKurallari.DersIcinAsync(db, 2);
        Assert.Equal((30, 70, 50, 85), (guncel.VizeYuzdesi, guncel.FinalYuzdesi, guncel.CiktiBasariEsigi, guncel.Araliklar[0].Alt));
    }

    [Fact]
    public async Task GecmisDonemDersiYazilamazAktifVeGelecekYazilir()
    {
        await using var db = YeniDb();
        db.Donemler.AddRange(
            new Donem { Id = 1, AkademikYil = "2025-2026", Yariyil = Yariyil.Bahar },
            new Donem { Id = 2, AkademikYil = "2026-2027", Yariyil = Yariyil.Guz, Aktif = true },
            new Donem { Id = 3, AkademikYil = "2026-2027", Yariyil = Yariyil.Bahar });
        foreach (var d in new[] { 1, 2, 3 })
        {
            db.DersAcilislari.Add(new DersAcilis { Id = d, DersId = 1, DonemId = d });
            db.DersEgitmenleri.Add(new DersEgitmen { DersAcilisId = d, KullaniciId = 5 });
        }
        await db.SaveChangesAsync();
        var yetki = new YetkiServisi(db);
        var hoca = Kullanici(5);

        Assert.False(await yetki.DegistirebilirMiAsync(hoca, 1));
        Assert.True(await yetki.DegistirebilirMiAsync(hoca, 2));
        Assert.True(await yetki.DegistirebilirMiAsync(hoca, 3));
    }

    [Fact]
    public async Task NotlarHazirDegilkenKesinlesmezKilitGerekcesizAcilmaz()
    {
        await using var db = YeniDb();
        db.DersAcilislari.Add(new DersAcilis { Id = 1, DersId = 1, DonemId = 1 });
        await db.SaveChangesAsync();
        var servis = new DonemSonuServisi(db, new IslemKaydiServisi(db));

        Assert.False((await servis.KesinlestirAsync(1, 1)).Basarili);
        Assert.Null((await db.DersAcilislari.FindAsync(1))!.KesinlesmeTarihi);

        (await db.DersAcilislari.FindAsync(1))!.KesinlesmeTarihi = DateTime.Now;
        await db.SaveChangesAsync();

        Assert.False((await servis.KilidiAcAsync(1, "  ", 1)).Basarili);
        Assert.True((await servis.KilidiAcAsync(1, "Final puanı düzeltilecek", 1)).Basarili);
        Assert.Null((await db.DersAcilislari.FindAsync(1))!.KesinlesmeTarihi);
    }
}
