using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services;
using SinavAnaliz.Services.Dosya;
using SinavAnaliz.Services.Sinavlar;

namespace SinavAnaliz.Tests;

public class PuanlamaHesaplayiciTestleri
{
    private static List<SoruBilgisi> Sorular(int n, params int[] iptaller) =>
        Enumerable.Range(1, n).Select(i => new SoruBilgisi(i, 100m / n, iptaller.Contains(i))).ToList();

    private static KitapcikAnahtari Anahtar(string cevaplar, int[]? siralama = null, Dictionary<int, string>? coklu = null) =>
        new("A", cevaplar, coklu ?? [], siralama);

    [Fact]
    public void DogruYanlisBosSayilir_VePuanHesaplanir()
    {
        var sonuc = PuanlamaHesaplayici.Puanla(Sorular(4), Anahtar("ABCD"), "AB*E");

        Assert.Equal(2, sonuc.Dogru);
        Assert.Equal(1, sonuc.Yanlis);   // E ≠ D
        Assert.Equal(1, sonuc.Bos);      // * (çift işaret) boş sayılır
        Assert.Equal(50m, sonuc.Toplam);
    }

    [Fact]
    public void KisaCevapDizisi_EksikSorularBosSayilir()
    {
        var sonuc = PuanlamaHesaplayici.Puanla(Sorular(4), Anahtar("ABCD"), "AB");
        Assert.Equal(2, sonuc.Bos);
    }

    [Fact]
    public void IptalSoru_HerkeseTamPuan()
    {
        var sonuc = PuanlamaHesaplayici.Puanla(Sorular(4, iptaller: 3), Anahtar("ABCD"), "    ");
        Assert.Equal(25m, sonuc.Toplam);
        Assert.Equal(CevapDurumu.Dogru, sonuc.Sorular.Single(s => s.SoruNo == 3).Durum);
    }

    [Fact]
    public void CokluDogru_IkiSikdaKabulEdilir()
    {
        var anahtar = Anahtar("ABCD", coklu: new() { [2] = "BC" });
        Assert.Equal(CevapDurumu.Dogru, PuanlamaHesaplayici.Puanla(Sorular(4), anahtar, "AC  ").Sorular[1].Durum);
    }

    [Fact]
    public void BKitapcigi_ANumarasinaCevrilir()
    {
        // B kitapçığı A'nın ters sırası: B1 = A4, B2 = A3, ...
        var bAnahtari = new KitapcikAnahtari("B", "DCBA", new Dictionary<int, string>(), [4, 3, 2, 1]);

        var sonuc = PuanlamaHesaplayici.Puanla(Sorular(4), bAnahtari, "DCAA"); // B3 yanlış → A2 yanlış

        Assert.Equal([1, 2, 3, 4], sonuc.Sorular.Select(s => s.SoruNo));
        Assert.Equal(CevapDurumu.Yanlis, sonuc.Sorular.Single(s => s.SoruNo == 2).Durum);
        Assert.Equal(3, sonuc.Dogru);
    }

    [Fact]
    public void SikSirasiFarkliKitapcik_CevapAHarfineCevrilir()
    {
        // B1 = A2 ve şıkları karışık: B'nin A şıkkı A'da C, B şıkkı A'da A, C şıkkı A'da B (harita "CAB").
        // A2'nin doğrusu B ise B kitapçığında doğru şık C'dir (C → B).
        var haritalar = new Dictionary<int, string> { [1] = "CAB" };
        var b = new KitapcikAnahtari("B", "CA", new Dictionary<int, string>(), [2, 1], haritalar);

        var dogru = PuanlamaHesaplayici.Puanla(Sorular(2), b, "CA");
        Assert.Equal(2, dogru.Dogru);
        Assert.Equal("B", dogru.Sorular.Single(s => s.SoruNo == 2).Cevap);   // B kitapçığında C işaretlendi → A harfi B

        var yanlis = PuanlamaHesaplayici.Puanla(Sorular(2), b, "AA");
        Assert.Equal(CevapDurumu.Yanlis, yanlis.Sorular.Single(s => s.SoruNo == 2).Durum);
        Assert.Equal("C", yanlis.Sorular.Single(s => s.SoruNo == 2).Cevap);  // B'nin A şıkkı = A kitapçığında C (çeldirici analizi)
    }

    [Theory]
    [InlineData("3:BACDE; 7:cab", true)]
    [InlineData("3:ABCDE", true)]       // aynı sıra, yazılmaz
    [InlineData("3:BBCDE", false)]
    [InlineData("3:ABF", false)]
    [InlineData("30:BA", false)]
    [InlineData("3-BA", false)]
    public void SikSiralamasiDogrulamasi(string metin, bool gecerli) =>
        Assert.Equal(gecerli, PuanlamaHesaplayici.SikSiralamasiniCoz(metin, 25).Hata == null);

    [Theory]
    [InlineData("3,1,2", 3, true)]
    [InlineData("1 2 3", 3, true)]   // aynı sıra → null döner
    [InlineData("3,3,1", 3, false)]
    [InlineData("4,1,2", 3, false)]
    [InlineData("1,2", 3, false)]
    public void SiralamaDogrulamasi(string metin, int n, bool gecerli) =>
        Assert.Equal(gecerli, PuanlamaHesaplayici.SiralamayiCoz(metin, n).Hata == null);

    [Fact]
    public void CokluDogruMetniCozulur()
    {
        var (d, hata) = PuanlamaHesaplayici.CokluDogrulariCoz("7:ba; 12:CD", 25);
        Assert.Null(hata);
        Assert.Equal("AB", d[7]);
        Assert.NotNull(PuanlamaHesaplayici.CokluDogrulariCoz("7:A", 25).Hata);
    }
}

public class OgrenciEslestiriciTestleri
{
    private static OptikSatir Optik(int satir, string numara, string ad) => new(satir, numara, "1", ad, "A", "ABCDE", "");

    private static readonly List<ListeOgrencisi> Liste =
    [
        new(1, "221103001", "SENA DOĞAN"),
        new(2, "221103002", "BURAK KILIÇ"),
        new(3, "221103013", "MUSTAFA KARACA"),
        new(4, "221103006", "ECE ARSLAN"),
    ];

    [Fact]
    public void KesinOneriVeGirmeyenAyrilir()
    {
        var sonuc = OgrenciEslestirici.Eslestir(
        [
            Optik(1, "221103001", "SENA DOĞAN"),
            Optik(2, "221103002", "BURAK KILIÇ"),
            Optik(3, "221113013", "MUSTAFA KARACA"),   // bir hane yanlış kodlanmış
            Optik(4, "999999999", "TANIMSIZ KİŞİ"),
        ], Liste);

        Assert.Equal(2, sonuc.Kesin);
        var oneri = sonuc.Satirlar.Single(s => s.Tur == EslesmeTuru.Oneri);
        Assert.Equal(3, oneri.Ogrenci!.OgrenciId);
        Assert.Equal(1, sonuc.Eslesmeyen);
        Assert.Equal([4], sonuc.OptigiOlmayanlar.Select(o => o.OgrenciId));  // sınava girmedi
    }

    [Fact]
    public void AdiFarkliysa_TekHaneFarkiTekBasinaYetmez()
    {
        var sonuc = OgrenciEslestirici.Eslestir([Optik(1, "221103007", "ZEYNEP ÖZ")], Liste);
        Assert.Equal(EslesmeTuru.Eslesmedi, sonuc.Satirlar[0].Tur);
    }

    [Fact]
    public void AdAyniNumaraTamamenFarkli_OneriOlur()
    {
        var sonuc = OgrenciEslestirici.Eslestir([Optik(1, "123456789", "ECE ARSLAN")], Liste);
        Assert.Equal(EslesmeTuru.Oneri, sonuc.Satirlar[0].Tur);
        Assert.Equal(4, sonuc.Satirlar[0].Ogrenci!.OgrenciId);
    }

    [Fact]
    public void KesilmisOptikAdi_ListedekiUzunAdlaEslesir() =>
        Assert.True(OgrenciEslestirici.AdBenzerligi("MEHMET ALİ YILDIRIMO", "MEHMET ALİ YILDIRIMOĞLU") > 0.99);

    [Theory]
    [InlineData("221103013", "221113013", 1)]
    [InlineData("221103013", "221130013", 1)]  // komşu iki hane yer değiştirmiş
    [InlineData("221103013", "221103013", 0)]
    [InlineData("221103013", "22110301", 99)]
    public void NumaraFarki(string a, string b, int beklenen) =>
        Assert.Equal(beklenen, OgrenciEslestirici.NumaraFarki(a, b));
}

public class KitapcikSiralamasiTestleri
{
    [Fact]
    public void SecilmeyenSoruVarsa_SiralamaKaydedilmez() =>
        Assert.Equal("1 sorunun A kitapçığındaki karşılığı seçilmedi.", PuanlamaHesaplayici.SiralamayiCoz("3,?,1", 3).Hata);

    [Fact]
    public async Task BKitapcigininKarsiliklariGirilmedenAnahtarKaydedilmez()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var kayit = new IslemKaydiServisi(db);
        var servis = new SinavServisi(db, new OptikFormServisi(db, kayit), kayit);
        var sinav = new Sinav { DersAcilisId = 1, Tur = SinavTuru.Vize, SoruTipi = SoruTipi.CoktanSecmeli, OlusturanId = 1 };
        db.Sinavlar.Add(sinav);
        await db.SaveChangesAsync();

        var sonuc = await servis.CevapAnahtariKaydetAsync(sinav.Id, new CevapAnahtariGirdisi
        {
            Onaylandi = true,
            SoruSayisi = 3,
            Kitapciklar = [new() { Kitapcik = "A", Cevaplar = "ABC" }, new() { Kitapcik = "B", Cevaplar = "CBA" }]
        }, 1);

        Assert.False(sonuc.Basarili);
        Assert.Equal("B kitapçığı: soruların A kitapçığındaki karşılıkları girilmedi.", sonuc.Mesaj);
    }

    [Fact]
    public async Task OnaylanmamisAnahtarKaydedilmez_OnaylananKaynagiylaSaklanir()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var kayit = new IslemKaydiServisi(db);
        var servis = new SinavServisi(db, new OptikFormServisi(db, kayit), kayit);
        var sinav = new Sinav { DersAcilisId = 1, Tur = SinavTuru.Vize, SoruTipi = SoruTipi.CoktanSecmeli, OlusturanId = 1 };
        db.Sinavlar.Add(sinav);
        await db.SaveChangesAsync();
        CevapAnahtariGirdisi Girdi(bool onay) => new()
        {
            Onaylandi = onay, Kaynak = "Yapay zekâ önerisi · elle düzeltildi", SoruSayisi = 3,
            Kitapciklar = [new() { Kitapcik = "A", Cevaplar = "ABC" }]
        };

        Assert.False((await servis.CevapAnahtariKaydetAsync(sinav.Id, Girdi(false), 7)).Basarili);
        Assert.Null(sinav.AnahtarOnayTarihi);
        Assert.Empty(db.CevapAnahtarlari);

        Assert.True((await servis.CevapAnahtariKaydetAsync(sinav.Id, Girdi(true), 7)).Basarili);
        Assert.Equal(("Yapay zekâ önerisi · elle düzeltildi", 7), (sinav.AnahtarKaynagi, sinav.AnahtarOnaylayanId));
        Assert.NotNull(sinav.AnahtarOnayTarihi);
        Assert.Equal(SinavDurumu.Eslestirme, sinav.Durum);
    }

    [Theory]
    [InlineData("kitapcik.PDF", BelgeMetni.Pdf)]
    [InlineData("tarama.jpeg", BelgeMetni.Jpeg)]
    [InlineData("tarama.png", BelgeMetni.Png)]
    [InlineData("eski.doc", null)]
    public void KitapcikBelgeTuru(string ad, string? tur)
    {
        Assert.Equal(tur, BelgeMetni.Tur(ad));
        if (tur is BelgeMetni.Jpeg or BelgeMetni.Png) Assert.True(BelgeMetni.DosyaOlarakOkunur(tur));
    }
}
