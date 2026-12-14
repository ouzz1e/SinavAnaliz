using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SinavAnaliz.Data;
using SinavAnaliz.Domain;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Services;
using SinavAnaliz.Services.Yetki;
using SinavAnaliz.Services.Yonetim;

namespace SinavAnaliz.Tests;

public class BolumBaskaniTestleri
{
    [Fact]
    public async Task Yeni_bolum_baskani_atanınca_onceki_baskanlik_rolunu_kaybeder()
    {
        var hizmetler = new ServiceCollection().AddLogging();
        hizmetler.AddDataProtection();
        var dbAdi = Guid.NewGuid().ToString();
        hizmetler.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(dbAdi));
        hizmetler.AddIdentityCore<Kullanici>(o => { o.Password.RequireUppercase = false; o.Password.RequireNonAlphanumeric = false; })
            .AddRoles<IdentityRole<int>>().AddEntityFrameworkStores<AppDbContext>();
        await using var sp = hizmetler.BuildServiceProvider();
        var db = sp.GetRequiredService<AppDbContext>();
        var um = sp.GetRequiredService<UserManager<Kullanici>>();
        var rm = sp.GetRequiredService<RoleManager<IdentityRole<int>>>();
        foreach (var r in Roller.Tumu) await rm.CreateAsync(new IdentityRole<int>(r));

        db.Fakulteler.Add(new Fakulte { Id = 1, Ad = "Teknoloji" });
        db.Bolumler.AddRange(new Bolum { Id = 1, Ad = "Bilgisayar", FakulteId = 1 }, new Bolum { Id = 2, Ad = "Elektrik", FakulteId = 1 });
        await db.SaveChangesAsync();

        async Task<Kullanici> Ekle(string ad, int bolum, params string[] roller)
        {
            var k = new Kullanici { AdSoyad = ad, Email = ad + "@selcuk.edu.tr", UserName = ad + "@selcuk.edu.tr", BolumId = bolum, Aktif = true };
            Assert.True((await um.CreateAsync(k, "gecici1234")).Succeeded);
            await um.AddToRolesAsync(k, roller);
            return k;
        }
        var dekan = await Ekle("dekan", 1, Roller.Dekan);
        var eski = await Ekle("eski", 1, Roller.OgretimElemani, Roller.BolumBaskani);
        var komsu = await Ekle("komsu", 2, Roller.OgretimElemani, Roller.BolumBaskani);

        var servis = new KullaniciYonetimServisi(db, um, new IslemKaydiServisi(db), new YetkiServisi(db));
        var kapsam = new YonetimKapsami(dekan.Id, false, true, false, 1, 1);
        var (sonuc, _) = await servis.OlusturAsync(new KullaniciFormu
        {
            AdSoyad = "Yeni Başkan", Eposta = "yeni@selcuk.edu.tr", BolumId = 1, Roller = [Roller.OgretimElemani, Roller.BolumBaskani]
        }, kapsam);

        Assert.True(sonuc.Basarili, sonuc.Mesaj);
        Assert.Contains("eski", sonuc.Mesaj);
        Assert.Equal(["yeni@selcuk.edu.tr", "komsu@selcuk.edu.tr"],
            (await um.GetUsersInRoleAsync(Roller.BolumBaskani)).Select(u => u.Email).OrderByDescending(e => e));
        Assert.True(await um.IsInRoleAsync(eski, Roller.OgretimElemani));   // öğretim elemanı olarak kalır
    }

    [Fact]
    public async Task Gecici_sifre_otuz_gun_gecerli_kullanici_kendi_sifresini_belirleyince_suresi_kalkar()
    {
        var hizmetler = new ServiceCollection().AddLogging();
        hizmetler.AddDataProtection();
        var dbAdi = Guid.NewGuid().ToString();
        hizmetler.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(dbAdi));
        hizmetler.AddIdentityCore<Kullanici>(o => { o.Password.RequireUppercase = false; o.Password.RequireNonAlphanumeric = false; })
            .AddRoles<IdentityRole<int>>().AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();
        await using var sp = hizmetler.BuildServiceProvider();
        var db = sp.GetRequiredService<AppDbContext>();
        var um = sp.GetRequiredService<UserManager<Kullanici>>();
        var rm = sp.GetRequiredService<RoleManager<IdentityRole<int>>>();
        foreach (var r in Roller.Tumu) await rm.CreateAsync(new IdentityRole<int>(r));
        db.Fakulteler.Add(new Fakulte { Id = 1, Ad = "Teknoloji" });
        db.Bolumler.Add(new Bolum { Id = 1, Ad = "Bilgisayar", FakulteId = 1 });
        var dekan = new Kullanici { AdSoyad = "Dekan", Email = "dekan@selcuk.edu.tr", UserName = "dekan@selcuk.edu.tr", BolumId = 1 };
        await db.SaveChangesAsync();
        await um.CreateAsync(dekan, "gecici1234");
        await um.AddToRoleAsync(dekan, Roller.Dekan);

        var servis = new KullaniciYonetimServisi(db, um, new IslemKaydiServisi(db), new YetkiServisi(db));
        var kapsam = new YonetimKapsami(dekan.Id, false, true, false, 1, 1);
        var (sonuc, sifre) = await servis.OlusturAsync(new KullaniciFormu
        {
            AdSoyad = "Yeni Hoca", Eposta = "yeni@selcuk.edu.tr", BolumId = 1, Roller = [Roller.OgretimElemani]
        }, kapsam);
        Assert.True(sonuc.Basarili, sonuc.Mesaj);

        var hoca = await um.FindByEmailAsync("yeni@selcuk.edu.tr");
        Assert.True(hoca!.SifreDegistirmeli);
        Assert.InRange(hoca.GeciciSifreSonTarihi!.Value, DateTime.Now.AddDays(29.9), DateTime.Now.AddDays(30.1));
        Assert.True(await um.CheckPasswordAsync(hoca, sifre!));

        // Süre dolmuş olsun; yönetici yeni geçici şifre verince süre yeniden başlar.
        hoca.GeciciSifreSonTarihi = DateTime.Now.AddDays(-1);
        await um.UpdateAsync(hoca);
        var (sonuc2, sifre2) = await servis.GeciciSifreVerAsync(hoca.Id, kapsam);
        Assert.True(sonuc2.Basarili, sonuc2.Mesaj);
        Assert.NotEqual(sifre, sifre2);
        Assert.True(hoca.GeciciSifreSonTarihi > DateTime.Now.AddDays(29.9));
    }
}
