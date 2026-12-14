using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services;
using SinavAnaliz.Services.Dosya;
using SinavAnaliz.Services.Sinavlar;
using SinavAnaliz.Services.Yonetim;

namespace SinavAnaliz.Tests;

/// <summary>Yönerge 3: not değişikliğinde eski/yeni değer, kullanıcı, tarih ve gerekçe saklanır.</summary>
public class NotDegisikligiTestleri
{
    private static AppDbContext Db() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task ElleDuzeltme_GerekcesizReddedilir_GerekceliKaydedilir()
    {
        await using var db = Db();
        var ogrenci = new Ogrenci { Numara = "193301061", AdSoyad = "AHMET BERAT TAKA" };
        var sinav = new Sinav { DersAcilisId = 1, Tur = SinavTuru.Vize, SoruTipi = SoruTipi.CoktanSecmeli, OlusturanId = 1, ToplamPuan = 100, Durum = SinavDurumu.Tamamlandi };
        var sonuc = new SinavSonucu { Ogrenci = ogrenci, HesaplananPuan = 60 };
        sinav.Sonuclar.Add(sonuc);
        db.Sinavlar.Add(sinav);
        await db.SaveChangesAsync();
        var kayit = new IslemKaydiServisi(db);
        var servis = new SinavServisi(db, new OptikFormServisi(db, kayit), kayit);

        var gerekcesiz = await servis.PuanDuzeltmeleriKaydetAsync(sinav.Id, new Dictionary<int, decimal?> { [sonuc.Id] = 68 }, 7);
        Assert.False(gerekcesiz.Basarili);
        db.ChangeTracker.Clear();
        Assert.Null((await db.SinavSonuclari.SingleAsync()).DuzeltilmisPuan);

        var gerekceli = await servis.PuanDuzeltmeleriKaydetAsync(sinav.Id, new Dictionary<int, decimal?> { [sonuc.Id] = 68 }, 7, "Sınav itirazı: 7. soru");
        Assert.True(gerekceli.Basarili);
        var d = await db.NotDegisiklikleri.SingleAsync();
        Assert.Equal((60m, 68m, 7, "Sınav itirazı: 7. soru"), (d.EskiPuan!.Value, d.YeniPuan!.Value, d.KullaniciId, d.Gerekce));

        // Değişmeyen puan yeniden gönderilince gerekçe istenmez, kayıt eklenmez
        Assert.True((await servis.PuanDuzeltmeleriKaydetAsync(sinav.Id, new Dictionary<int, decimal?> { [sonuc.Id] = 68 }, 7)).Basarili);
        Assert.Equal(1, await db.NotDegisiklikleri.CountAsync());
    }

    [Fact]
    public async Task AcikUclu_TamamlanmadanOnceKayitYok_SonradanGerekceIster()
    {
        await using var db = Db();
        var ogrenci = new Ogrenci { Numara = "233311060", AdSoyad = "MEHMET ALİ YÜREK" };
        var acilis = new DersAcilis { DersId = 1, DonemId = 1 };
        acilis.Kayitlar.Add(new DersKaydi { Ogrenci = ogrenci });
        var sinav = new Sinav { DersAcilis = acilis, Tur = SinavTuru.Final, SoruTipi = SoruTipi.AcikUclu, OlusturanId = 1, Durum = SinavDurumu.Puanlar };
        sinav.Sorular.Add(new Soru { No = 1, MaxPuan = 50 });
        sinav.Sorular.Add(new Soru { No = 2, MaxPuan = 50 });
        db.Sinavlar.Add(sinav);
        await db.SaveChangesAsync();
        var servis = new AcikUcluServisi(db, new IslemKaydiServisi(db));

        OgrenciPuanGirdisi Girdi(decimal s1, decimal s2) => new(ogrenci.Id, false, new Dictionary<int, decimal?> { [1] = s1, [2] = s2 });

        // İlk giriş: değişiklik sayılmaz
        Assert.True((await servis.PuanlariKaydetAsync(sinav.Id, [Girdi(30, 20)], 7)).Basarili);
        Assert.Empty(db.NotDegisiklikleri);

        sinav.Durum = SinavDurumu.Tamamlandi;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        Assert.False((await servis.PuanlariKaydetAsync(sinav.Id, [Girdi(30, 25)], 7)).Basarili);
        db.ChangeTracker.Clear();
        Assert.Equal(50m, (await db.SinavSonuclari.SingleAsync()).HesaplananPuan);

        Assert.True((await servis.PuanlariKaydetAsync(sinav.Id, [Girdi(30, 25)], 7, "Toplama hatası")).Basarili);
        var d = await db.NotDegisiklikleri.SingleAsync();
        Assert.Equal((50m, 55m, "S2: 20 → 25"), (d.EskiPuan!.Value, d.YeniPuan!.Value, d.Ayrinti));
    }
}

/// <summary>Yönerge 2 ve 8: yardımcı öğretim elemanı atanabilir ve yetkisi kaldırılabilir.</summary>
public class YardimciOgretimElemaniTestleri
{
    [Fact]
    public async Task YardimciAtanirKaldirilir_VeYeniDonemeTasinmaz()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var rol = new IdentityRole<int> { Id = 1, Name = Roller.OgretimElemani };
        var sorumlu = new Kullanici { Id = 10, AdSoyad = "Sorumlu Hoca", Aktif = true };
        var yardimci = new Kullanici { Id = 11, AdSoyad = "Yardımcı Hoca", Aktif = true };
        db.Roles.Add(rol);
        db.Users.AddRange(sorumlu, yardimci);
        db.UserRoles.AddRange(new IdentityUserRole<int> { UserId = 10, RoleId = 1 }, new IdentityUserRole<int> { UserId = 11, RoleId = 1 });
        var bolum = new Bolum { Ad = "Bilgisayar Mühendisliği", Fakulte = new Fakulte { Ad = "Teknoloji Fakültesi" } };
        var guz = new Donem { AkademikYil = "2026-2027", Yariyil = Yariyil.Guz };
        var bahar = new Donem { AkademikYil = "2026-2027", Yariyil = Yariyil.Bahar };
        var acilis = new DersAcilis { Ders = new Ders { Kod = "BMU201", Ad = "Veri Yapıları", Bolum = bolum }, Donem = guz };
        acilis.Egitmenler.Add(new DersEgitmen { KullaniciId = 10 });
        db.DersAcilislari.Add(acilis);
        db.Donemler.Add(bahar);
        await db.SaveChangesAsync();
        var servis = new DersServisi(db, new IslemKaydiServisi(db));

        Assert.True((await servis.YardimciEkleAsync(acilis.Id, 11, 10)).Basarili);
        Assert.False((await servis.YardimciEkleAsync(acilis.Id, 11, 10)).Basarili);   // zaten eğitmen
        Assert.True(await db.DersEgitmenleri.AnyAsync(e => e.KullaniciId == 11 && e.Yardimci));

        // Dönem kopyalanırken yardımcılık taşınmaz
        await servis.AcilislariKopyalaAsync(guz.Id, bahar.Id, 10);
        Assert.Equal([10], await db.DersEgitmenleri.Where(e => e.DersAcilis.DonemId == bahar.Id).Select(e => e.KullaniciId).ToListAsync());

        Assert.False((await servis.YardimciKaldirAsync(acilis.Id, 10, 10)).Basarili);  // sorumlu, yardımcı değil
        Assert.True((await servis.YardimciKaldirAsync(acilis.Id, 11, 10)).Basarili);
        Assert.False(await db.DersEgitmenleri.AnyAsync(e => e.DersAcilisId == acilis.Id && e.KullaniciId == 11));
    }
}
