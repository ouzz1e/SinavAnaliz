using SinavAnaliz.Services.Analiz;

namespace SinavAnaliz.Tests;

public class SinavAnalizHesaplayiciTestleri
{
    private static AnalizOgrencisi Ogrenci(int id, params (decimal Puan, string? Cevap)[] sorular) =>
        new(id, sorular.Sum(s => s.Puan), sorular.Select((s, i) => (No: i + 1, s)).ToDictionary(x => x.No, x => x.s));

    [Fact]
    public void GenelIstatistikler()
    {
        var g = SinavAnalizHesaplayici.GenelHesapla(
            [new(1, 40, new Dictionary<int, (decimal, string?)>()), new(2, 60, new Dictionary<int, (decimal, string?)>()),
             new(3, 80, new Dictionary<int, (decimal, string?)>()), new(4, 100, new Dictionary<int, (decimal, string?)>())], girmeyen: 1);

        Assert.Equal(70m, g.Ortalama);
        Assert.Equal(70m, g.Medyan);                 // çift sayıda: ortadaki ikisinin ortalaması
        Assert.Equal(25.82m, g.StdSapma);            // örneklem std (n−1)
        Assert.Equal(1, g.Dagilim[9]);               // 100 son aralığa düşer
        Assert.Equal(1, g.Girmeyen);
    }

    [Fact]
    public void GuclukVeAyirtEdicilik_UstVeAlt27()
    {
        // 10 öğrenci: en iyi 3 (üst %27) soruyu doğru, en kötü 3 yanlış yapıyor
        var ogrenciler = Enumerable.Range(1, 10).Select(i =>
            Ogrenci(i, (i > 7 ? 10 : i > 3 ? (i % 2) * 10 : 0, null), (i * 9, null))).ToList();
        var soru = new AnalizSorusu(1, 10, false, null, []);

        var a = SinavAnalizHesaplayici.SoruHesapla(soru, ogrenciler, coktanSecmeli: false);

        Assert.Equal(0.5m, a.Guclik);                // 5/10 doğru
        Assert.Equal(1m, a.AyirtEdicilik);           // üst 3: hepsi doğru, alt 3: hiç
        Assert.Equal("Orta", a.GuclukYorumu);
        Assert.Equal("Çok iyi", a.AyirtEdicilikYorumu);
    }

    [Fact]
    public void AzKatilimdaAyirtEdicilikHesaplanmaz()
    {
        var a = SinavAnalizHesaplayici.SoruHesapla(new AnalizSorusu(1, 10, false, null, []),
            [Ogrenci(1, (10, null)), Ogrenci(2, (0, null))], false);
        Assert.Null(a.AyirtEdicilik);
    }

    [Fact]
    public void Celdirici_YanlisSikDogrudanCokSecilirseUyari()
    {
        var o = new[] { "B", "B", "B", "A", " " }.Select((c, i) => Ogrenci(i, (c == "A" ? 4 : 0, c))).ToList();
        var a = SinavAnalizHesaplayici.SoruHesapla(new AnalizSorusu(1, 4, false, "A", []), o, coktanSecmeli: true);

        Assert.Equal(3, a.SikDagilimi!["B"]);
        Assert.Equal(1, a.SikDagilimi["Boş"]);
        Assert.Contains("B şıkkı", a.Uyari);
    }

    [Fact]
    public void CiktiBasarisi_PuanAgirlikliVeIptalHaric()
    {
        var sorular = new List<AnalizSorusu>
        {
            new(1, 20, false, null, [7]),
            new(2, 30, false, null, [7]),
            new(3, 50, true, null, [7]),   // iptal: hesaba katılmaz
        };
        var ogrenciler = new List<AnalizOgrencisi> { Ogrenci(1, (20, null), (30, null), (50, null)), Ogrenci(2, (10, null), (0, null), (50, null)) };

        var c = SinavAnalizHesaplayici.CiktiHesapla(new AnalizCiktisi(7, "ÖÇ1", "x"), sorular, ogrenciler, esik: 60);

        // Öğrenci 1: 50/50 = %100, öğrenci 2: 10/50 = %20 → ortalama %60
        Assert.Equal(60m, c.Basari);
        Assert.Equal(50m, c.EsigiGecenOrani);
        Assert.True(c.Saglandi);
        Assert.Equal([1, 2], c.Sorular);
    }

    [Fact]
    public void OlculmeyenCiktiVeEsikAltiBulgulardaGecer()
    {
        var c = new List<CiktiAnalizi>
        {
            new(1, "ÖÇ1", "Veri yapıları", [1], 42, 20, false),
            new(2, "ÖÇ2", "Graf", [], null, null, null)
        };
        var s = new List<SoruAnalizi> { new(1, 10, false, 4, 0.4m, 0.3m, "Zor", "İyi", null, null, null, [1]) };
        var b = SinavAnalizHesaplayici.Bulgular(new GenelIstatistik(10, 0, 50, 50, 10, 0, 100, new int[10]), s, c, 60);

        Assert.Contains(b, x => x.StartsWith("ÖÇ1") && x.Contains("%42") && x.Contains("1. soru"));
        Assert.Contains(b, x => x.Contains("ÖÇ2 bu sınavda hiçbir soruyla ölçülmemiş"));
    }
}

public class HarfNotuHesaplayiciTestleri
{
    // Yönerge Tablo 1
    private static readonly List<HarfAraligi> Tablo =
    [
        new("AA", 88, 100, 4), new("BA", 80, 87, 3.5m), new("BB", 73, 79, 3), new("CB", 66, 72, 2.5m),
        new("CC", 60, 65, 2), new("DC", 50, 59, 1.5m), new("FF", 0, 49, 0)
    ];

    private static DonemNotu Not(SinavPuani? v, SinavPuani? f, SinavPuani? b = null) =>
        HarfNotuHesaplayici.Hesapla(v, f, b, 40, 60, Tablo);

    [Fact]
    public void Formul_VeYuvarlama()
    {
        // 70×0,4 + 64,25×0,6 = 28 + 38,55 = 66,55 → 67 → CB
        var n = Not(new(70, false), new(64.25m, false));
        Assert.Equal(67, n.Hbn);
        Assert.Equal("CB", n.Harf);
    }

    [Fact]
    public void Bilesenler_GrupIciAgirliklaHesaplanir()
    {
        // Ara grup = 60×0,7 + proje 90×0,2 + quiz 50×0,1 = 42 + 18 + 5 = 65
        // Final grup = 70×0,8 + ödev 100×0,2 = 56 + 20 = 76
        // Başarı = 65×0,4 + 76×0,6 = 26 + 45,6 = 71,6 → 72 → CB
        var n = HarfNotuHesaplayici.Hesapla(new(60, false), new(70, false), null, 40, 60, Tablo,
            new GrupAgirliklari(70, 80), [new(20, 90), new(10, 50)], [new(20, 100)], 0);
        Assert.Equal(72, n.Hbn);
        Assert.Equal("CB", n.Harf);
    }

    [Fact]
    public void Bonus_EnSonEklenir_100uGecmez()
    {
        var n = HarfNotuHesaplayici.Hesapla(new(70, false), new(64.25m, false), null, 40, 60, Tablo, GrupAgirliklari.Varsayilan, [], [], 5);
        Assert.Equal(72, n.Hbn);   // 66,55 + 5 = 71,55 → 72
        Assert.Contains("bonus", n.Aciklama);
        Assert.Equal(100, HarfNotuHesaplayici.Hesapla(new(100, false), new(98, false), null, 40, 60, Tablo, GrupAgirliklari.Varsayilan, [], [], 10).Hbn);
    }

    [Fact]
    public void YarimYukariYuvarlanir()
    {
        // 50×0,4 + 82,5×0,6 = 20 + 49,5 = 69,5 → 70
        Assert.Equal(70, Not(new(50, false), new(82.5m, false)).Hbn);
    }

    [Fact]
    public void ButunlemeFinalinYerineGecer()
    {
        var n = Not(new(50, false), new(20, false), new(70, false));  // 20 + 42 = 62 → CC
        Assert.Equal(62, n.Hbn);
        Assert.Equal("CC", n.Harf);
        Assert.Contains("Bütünleme", n.Aciklama);
    }

    [Fact]
    public void FinaleGirmeyenFF_ButunlemeyeGirdiyseHesaplanir()
    {
        Assert.Equal("FF", Not(new(90, false), new(0, true)).Harf);
        Assert.Equal("BB", Not(new(90, false), new(0, true), new(70, false)).Harf);   // 36 + 42 = 78
    }

    [Fact]
    public void VizeyeGirmeyenVizeSifirAlir()
    {
        var n = Not(new(0, true), new(100, false));   // 0 + 60 = 60 → CC
        Assert.Equal("CC", n.Harf);
        Assert.Contains("Vize 0", n.Aciklama);
    }

    [Theory]
    [InlineData(88, "AA")] [InlineData(87, "BA")] [InlineData(59, "DC")] [InlineData(49, "FF")]
    public void SinirDegerler(int hbn, string harf) =>
        Assert.Equal(harf, Not(new(hbn, false), new(hbn, false)).Harf);
}
