using ClosedXML.Excel;
using SinavAnaliz.Services.Dosya;
using SinavAnaliz.Services.Sinavlar;

namespace SinavAnaliz.Tests;

public class OgrenmeCiktisiMetinTestleri
{
    [Theory]
    [InlineData("ÖÇ1: Temel veri yapılarını tanımlar", "Temel veri yapılarını tanımlar")]
    [InlineData("öç 2 - Algoritma karmaşıklığını hesaplar", "Algoritma karmaşıklığını hesaplar")]
    [InlineData("3. Ağaç yapılarını uygular", "Ağaç yapılarını uygular")]
    [InlineData("4) Graf algoritmalarını kullanır", "Graf algoritmalarını kullanır")]
    [InlineData("• Sıralama algoritmalarını karşılaştırır", "Sıralama algoritmalarını karşılaştırır")]
    [InlineData("2024 yılı müfredatına göre…", "2024 yılı müfredatına göre…")] // sayı ile başlayan cümle bozulmaz
    public void BologndanYapistirilanOnekAtilir(string girdi, string beklenen) =>
        Assert.Equal(beklenen, OgrenmeCiktisiServisi.OnekiAt(girdi));

    [Fact]
    public void HerSatirAyriCiktiBosSatirlarAtlanir()
    {
        var satirlar = OgrenmeCiktisiServisi.SatirlaraAyir("ÖÇ1: Bir\r\n\r\nÖÇ2: İki\n   \n3. Üç");
        Assert.Equal(["Bir", "İki", "Üç"], satirlar);
    }
}

public class PuanExceliTestleri
{
    [Fact]
    public void SablonDoldurulupGeriOkunabilir()
    {
        var sorular = new List<(int, decimal)> { (1, 20), (2, 30), (3, 25), (4, 25) };
        var sablon = PuanExceli.SablonOlustur("BMU201 Final", sorular,
        [
            new("021103001", "Sena Doğan", false, new Dictionary<int, decimal?> { [1] = 15 }),
            new("221103002", "Burak Kılıç", false, new Dictionary<int, decimal?>()),
            new("221103003", "Ufuk Kılıç", true, new Dictionary<int, decimal?>()),
        ]);

        // Hoca Excel'de puanları dolduruyor
        using var kitap = new XLWorkbook(new MemoryStream(sablon));
        var s = kitap.Worksheet(1);
        s.Cell(4, 5).Value = 22.5;     // Sena S2
        s.Cell(5, 4).Value = "12,5";   // Burak S1: virgüllü metin
        s.Cell(5, 6).Value = "on";     // hatalı giriş
        using var akis = new MemoryStream();
        kitap.SaveAs(akis);
        akis.Position = 0;

        var (satirlar, hatalar) = PuanExceli.Oku(akis);

        Assert.Equal(3, satirlar.Count);
        Assert.Equal("021103001", satirlar[0].Numara);             // baştaki sıfır korunur
        Assert.Equal(15m, satirlar[0].Puanlar[1]);
        Assert.Equal(22.5m, satirlar[0].Puanlar[2]);
        Assert.Null(satirlar[0].Puanlar[3]);
        Assert.Equal(12.5m, satirlar[1].Puanlar[1]);
        Assert.True(satirlar[2].Girmedi);
        Assert.Single(hatalar);
        Assert.Contains("S3", hatalar[0]);
    }
}
