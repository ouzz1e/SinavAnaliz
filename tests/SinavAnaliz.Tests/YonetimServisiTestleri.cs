using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services;
using SinavAnaliz.Services.Yonetim;

namespace SinavAnaliz.Tests;

public class YonetimServisiTestleri
{
    private static AppDbContext BellekteVeritabani() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Theory]
    [InlineData("2026-2027", true)]
    [InlineData("2026-2028", false)]
    [InlineData("2026/2027", false)]
    [InlineData("26-27", false)]
    [InlineData("1999-2000", false)]
    public void AkademikYil_ArdisikIkiYilOlmali(string yil, bool beklenen) =>
        Assert.Equal(beklenen, KurumServisi.AkademikYilGecerliMi(yil));

    [Theory]
    [InlineData("bmu 201", "BMU201")]
    [InlineData(" Bil 101 ", "BİL101")] // Türkçe büyük harf: i → İ
    public void DersKodu_BoslukSuzEveBuyukHarf(string girdi, string beklenen) =>
        Assert.Equal(beklenen, DersServisi.DersKoduDuzenle(girdi));

    [Fact]
    public void GeciciSifre_KimlikKurallariniKarsilar()
    {
        for (var i = 0; i < 50; i++)
        {
            var s = KullaniciYonetimServisi.GeciciSifreUret();
            Assert.Equal(8, s.Length);
            Assert.Contains(s, char.IsDigit);
            Assert.Contains(s, char.IsLower);
        }
    }

    [Fact]
    public async Task DonemAktifYap_YalnizcaBirDonemAktifKalir()
    {
        await using var db = BellekteVeritabani();
        var servis = new KurumServisi(db, new IslemKaydiServisi(db));

        await servis.DonemEkleAsync("2025-2026", Yariyil.Bahar, aktifYap: false, yapanId: 1); // ilk dönem otomatik aktif
        await servis.DonemEkleAsync("2026-2027", Yariyil.Guz, aktifYap: true, yapanId: 1);

        var aktifler = await db.Donemler.Where(d => d.Aktif).ToListAsync();
        Assert.Single(aktifler);
        Assert.Equal("2026-2027", aktifler[0].AkademikYil);

        var tekrar = await servis.DonemEkleAsync("2026-2027", Yariyil.Guz, false, 1);
        Assert.False(tekrar.Basarili);
    }

    [Fact]
    public async Task SinavGirilmisAcilis_Kaldirilamaz_VeDersSilinemez()
    {
        await using var db = BellekteVeritabani();
        var bolum = new Bolum { Ad = "Bilgisayar Mühendisliği", Fakulte = new Fakulte { Ad = "Teknoloji Fakültesi" } };
        var donem = new Donem { AkademikYil = "2026-2027", Yariyil = Yariyil.Guz, Aktif = true };
        var acilis = new DersAcilis { Ders = new Ders { Kod = "BMU201", Ad = "Veri Yapıları", Bolum = bolum }, Donem = donem };
        acilis.Sinavlar.Add(new Sinav { Tur = SinavTuru.Vize, SoruTipi = SoruTipi.CoktanSecmeli, OlusturanId = 1 });
        db.DersAcilislari.Add(acilis);
        await db.SaveChangesAsync();

        var servis = new DersServisi(db, new IslemKaydiServisi(db));

        Assert.False((await servis.AcilisSilAsync(acilis.Id, 1)).Basarili);
        Assert.False((await servis.DersSilAsync(acilis.DersId, 1)).Basarili);
        Assert.Equal(1, await db.DersAcilislari.CountAsync());
    }

    [Fact]
    public async Task AcilisKopyalama_HedefteOlanlariAtlar()
    {
        await using var db = BellekteVeritabani();
        var bolum = new Bolum { Ad = "Bilgisayar Mühendisliği", Fakulte = new Fakulte { Ad = "Teknoloji Fakültesi" } };
        var guz = new Donem { AkademikYil = "2025-2026", Yariyil = Yariyil.Guz };
        var bahar = new Donem { AkademikYil = "2025-2026", Yariyil = Yariyil.Bahar, Aktif = true };
        var d1 = new Ders { Kod = "BMU101", Ad = "Programlama", Bolum = bolum };
        var d2 = new Ders { Kod = "BMU102", Ad = "Algoritmalar", Bolum = bolum };
        db.DersAcilislari.AddRange(
            new DersAcilis { Ders = d1, Donem = guz },
            new DersAcilis { Ders = d2, Donem = guz },
            new DersAcilis { Ders = d1, Donem = bahar });
        await db.SaveChangesAsync();

        var sonuc = await new DersServisi(db, new IslemKaydiServisi(db)).AcilislariKopyalaAsync(guz.Id, bahar.Id, 1);

        Assert.True(sonuc.Basarili);
        Assert.Equal(2, await db.DersAcilislari.CountAsync(a => a.DonemId == bahar.Id));
    }
}
