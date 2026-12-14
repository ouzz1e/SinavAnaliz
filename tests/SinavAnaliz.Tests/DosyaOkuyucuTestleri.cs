using System.Text;
using ClosedXML.Excel;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;
using SinavAnaliz.Services.Dosya;

namespace SinavAnaliz.Tests;

public class OptikDosyaOkuyucuTestleri
{
    // Bitişik alanlı bir format: [9 numara][1 tür][20 ad soyad][1 kitapçık][cevaplar]
    private static readonly OptikFormSablonu Sablon = new()
    {
        SinavTuruBaslangic = 9, AdSoyadBaslangic = 10, KitapcikBaslangic = 30, CevapBaslangic = 31, CevapUzunluk = 10
    };

    private static string Satir(string numara, char tur, string ad, char kitapcik, string cevaplar) =>
        numara + tur + ad.PadRight(20)[..20] + kitapcik + cevaplar;

    [Fact]
    public void AlanlariSablonaGoreAyirir_VeAnahtarSatiriniAyriTutar()
    {
        var metin = string.Join("\r\n",
            Satir("000000000", '1', "CEVAP ANAHTARI", 'A', "ABCDEABCDE"),
            Satir("211103001", '1', "ALİ  VELİ", 'A', "ABCD ABCDA"),
            "",
            Satir("211103002", '1', "AYŞE ŞAHİNOĞLU", 'B', "EDCBAEDCBA"));

        var sonuc = OptikDosyaOkuyucu.Oku(Encoding.UTF8.GetBytes(metin), Sablon);

        Assert.Single(sonuc.CevapAnahtarlari);
        Assert.Equal("ABCDEABCDE", sonuc.CevapAnahtarlari[0].Cevaplar);
        Assert.Equal(2, sonuc.Ogrenciler.Count);

        var ali = sonuc.Ogrenciler[0];
        Assert.Equal("211103001", ali.Numara);
        Assert.Equal(SinavTuru.Vize, ali.SinavTuru);
        Assert.Equal("ALİ VELİ", ali.AdSoyad);   // fazla boşluk temizlenir
        Assert.Equal("A", ali.Kitapcik);
        Assert.Equal("ABCD ABCDA", ali.Cevaplar); // boş bırakılan soru boşluk olarak korunur
        Assert.Equal(4, sonuc.Ogrenciler[1].SatirNo);
        Assert.Empty(sonuc.Uyarilar);
    }

    [Fact]
    public void Windows1254Dosyada_TurkceKarakterlerBozulmaz()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var bayt = Encoding.GetEncoding(1254).GetBytes(Satir("211103002", '2', "IŞIL ÇAĞLAR ÖZGÜ", 'A', "ABCDEABCDE"));

        var sonuc = OptikDosyaOkuyucu.Oku(bayt, Sablon);

        Assert.StartsWith("Windows-1254", sonuc.Kodlama);
        Assert.Equal("IŞIL ÇAĞLAR ÖZGÜ", sonuc.Ogrenciler[0].AdSoyad);
        Assert.Equal(SinavTuru.Final, sonuc.Ogrenciler[0].SinavTuru);
    }

    [Fact]
    public void BozukSatirlarIcinUyariUretir()
    {
        var metin = string.Join("\n",
            Satir("2111O3001", '1', "HARF O İLE NUMARA", 'A', "ABCDEABCDE"),
            Satir("211103005", '1', "BİR", 'A', "ABCDEABCDE"),
            Satir("211103005", '1', "İKİ", 'A', "ABCDEABCDE"),
            "211103009 KISA");

        var uyarilar = OptikDosyaOkuyucu.Oku(Encoding.UTF8.GetBytes(metin), Sablon).Uyarilar;

        Assert.Contains(uyarilar, u => u.Contains("numarası okunamadı"));
        Assert.Contains(uyarilar, u => u.Contains("iki kez"));
        Assert.Contains(uyarilar, u => u.Contains("beklenenden kısa"));
    }

    [Fact]
    public void AdSoyadUzunluguDegisinceDigerAlanlarKayar()
    {
        // Dekanlığın onayladığı yeni format: ad soyad 25 karakter
        var sablon = new OptikFormSablonu
        {
            SinavTuruBaslangic = 9, AdSoyadBaslangic = 10, AdSoyadUzunluk = 25, KitapcikBaslangic = 35, CevapBaslangic = 36, CevapUzunluk = 5
        };
        var satir = "211103001" + "3" + "MEHMET ALİ YILDIRIMOĞLU".PadRight(25) + "B" + "AACCE";

        var ogrenci = OptikDosyaOkuyucu.Oku(Encoding.UTF8.GetBytes(satir), sablon).Ogrenciler.Single();

        Assert.Equal("MEHMET ALİ YILDIRIMOĞLU", ogrenci.AdSoyad);
        Assert.Equal("B", ogrenci.Kitapcik);
        Assert.Equal("AACCE", ogrenci.Cevaplar);
        Assert.Equal(SinavTuru.Butunleme, ogrenci.SinavTuru);
    }

    [Fact]
    public void CakisanAlanlarSablonDogrulamasindaYakalanir()
    {
        var sablon = new OptikFormSablonu { AdSoyadUzunluk = 25 }; // ad soyad 21–45, cevaplar 42'de başlıyor → çakışma
        Assert.Contains(OptikDosyaOkuyucu.SablonuDogrula(sablon), h => h.Contains("çakışıyor"));
        Assert.Empty(OptikDosyaOkuyucu.SablonuDogrula(new OptikFormSablonu()));
    }
}

/// <summary>Hocanın verdiği gerçek optik okuyucu çıktısından alınmış satırlarla varsayılan format.</summary>
public class GercekOptikFormatiTestleri
{
    private static string Satir(string numara, string tur, string kitapcik, string ad, string cevaplar) =>
        (numara + new string(' ', 9) + tur + " " + kitapcik + ad.PadRight(20) + " " + cevaplar.PadRight(100)).TrimEnd();

    [Fact]
    public void VarsayilanSablon_GercekDosyayiOkur()
    {
        var metin = string.Join("\r\n",
            Satir("000000000", " ", "A", "", "EECBADCCEBADCAEDBCCDABAEC") + "   ",
            Satir("000000000", " ", "B", "", "AEDBCCDABAECAEECBADCCEBAD"),
            Satir("233311060", "1", "B", "MEHMET ALİ YÜREK", "DABADCAABCCDABAECAEECBADC") + "     ",
            Satir("2133110 2", "1", "B", "AHMET MEHMET", "AECAEECBBAEDCCACCEECABBDD"),
            Satir("203301046", "1", "B", "DENİZ CANDENİZCİ", "AEDBCCDABAECAEECBADAAABBC"));   // son satır kırpılmış

        var sonuc = OptikDosyaOkuyucu.Oku(Encoding.UTF8.GetBytes(metin), new OptikFormSablonu());

        Assert.Equal(["A", "B"], sonuc.CevapAnahtarlari.Select(a => a.Kitapcik));
        Assert.Equal("EECBADCCEBADCAEDBCCDABAEC", sonuc.CevapAnahtarlari[0].Cevaplar);
        Assert.Null(sonuc.CevapAnahtarlari[0].SinavTuruKodu);
        Assert.Equal(25, sonuc.EnUzunCevap);

        var mehmet = sonuc.Ogrenciler[0];
        Assert.Equal(("233311060", "MEHMET ALİ YÜREK", "B", SinavTuru.Vize), (mehmet.Numara, mehmet.AdSoyad, mehmet.Kitapcik, mehmet.SinavTuru!.Value));
        Assert.Equal("DABADCAABCCDABAECAEECBADC", mehmet.Cevaplar);

        // Okuyucunun bir haneyi okuyamadığı numara: uyarı verilir, satır eşleştirmede elle bağlanır
        Assert.Equal("2133110 2", sonuc.Ogrenciler[1].Numara);
        Assert.Contains(sonuc.Uyarilar, u => u.Contains("2133110 2"));
        Assert.Equal("AEDBCCDABAECAEECBADAAABBC", sonuc.Ogrenciler[2].Cevaplar);
    }
}

public class SinifListesiOkuyucuTestleri
{
    private static MemoryStream Excel(Action<IXLWorksheet> doldur)
    {
        using var kitap = new XLWorkbook();
        doldur(kitap.AddWorksheet("Liste"));
        var akis = new MemoryStream();
        kitap.SaveAs(akis);
        akis.Position = 0;
        return akis;
    }

    [Fact]
    public void BaslikliVeAyriAdSoyadSutunlariniBirlestirir()
    {
        using var akis = Excel(s =>
        {
            s.Cell("A1").Value = "BMU201 Veri Yapıları - Sınıf Listesi";
            s.Cell("A3").Value = "Sıra"; s.Cell("B3").Value = "Öğrenci No"; s.Cell("C3").Value = "Adı"; s.Cell("D3").Value = "Soyadı"; s.Cell("E3").Value = "Not";
            s.Cell("A4").Value = 1; s.Cell("B4").Value = "211103001"; s.Cell("C4").Value = "Ali"; s.Cell("D4").Value = "Veli";
            s.Cell("A5").Value = 2; s.Cell("B5").Value = 211103002; s.Cell("C5").Value = "Ayşe Nur"; s.Cell("D5").Value = "Şahin";
        });

        var sonuc = SinifListesiOkuyucu.Oku(akis);

        Assert.Empty(sonuc.Uyarilar);
        Assert.Equal([("211103001", "Ali Veli"), ("211103002", "Ayşe Nur Şahin")],
            sonuc.Ogrenciler.Select(o => (o.Numara, o.AdSoyad)));
    }

    [Fact]
    public void TekSutunAdSoyad_VeBaslikYoksaSagdakiMetinSutunuKullanilir()
    {
        using var akis = Excel(s =>
        {
            s.Cell("B2").Value = "211103010"; s.Cell("C2").Value = "MEHMET   ÖZ";
            s.Cell("B3").Value = "211103011"; s.Cell("C3").Value = "ZEYNEP KAYA";
            s.Cell("B4").Value = "211103010"; s.Cell("C4").Value = "TEKRAR";
        });

        var sonuc = SinifListesiOkuyucu.Oku(akis);

        Assert.Equal(2, sonuc.Ogrenciler.Count);
        Assert.Equal("MEHMET ÖZ", sonuc.Ogrenciler[0].AdSoyad);
        Assert.Contains(sonuc.Uyarilar, u => u.Contains("iki kez"));
    }

    [Fact]
    public void ObisFormati_OgrencinoAdsoyadSinavnotu()
    {
        // Hocanın verdiği OBİS listesi: başlık "OGRENCINO | ADSOYAD | SINAVNOTU", numara sayı hücresinde
        using var akis = Excel(s =>
        {
            s.Cell("A1").Value = "OGRENCINO"; s.Cell("B1").Value = "ADSOYAD"; s.Cell("C1").Value = "SINAVNOTU";
            s.Cell("A2").Value = 193301061; s.Cell("B2").Value = "AHMET BERAT TAKA";
            s.Cell("A3").Value = 233311060; s.Cell("B3").Value = "MEHMET ALİ YÜREK";
        });

        var sonuc = SinifListesiOkuyucu.Oku(akis);

        Assert.Empty(sonuc.Uyarilar);
        Assert.Equal("Numara: A sütunu, Ad soyad: B sütunu", sonuc.SutunBilgisi);
        Assert.Equal([("193301061", "AHMET BERAT TAKA"), ("233311060", "MEHMET ALİ YÜREK")],
            sonuc.Ogrenciler.Select(o => (o.Numara, o.AdSoyad)));
    }

    [Fact]
    public void ObisNotDosyasi_ListeDuzenindeVeTamSayiPuanla()
    {
        var bayt = ObisNotDosyasi.Olustur(
        [
            new("193301061", "AHMET BERAT TAKA", 72.5m),
            new("223301016", "ALİ VELİ", null),          // sınava girmedi
            new("233311060", "MEHMET ALİ YÜREK", 64.4m),
        ]);

        using var kitap = new XLWorkbook(new MemoryStream(bayt));
        var s = kitap.Worksheet(1);
        Assert.Equal(["OGRENCINO", "ADSOYAD", "SINAVNOTU"], Enumerable.Range(1, 3).Select(c => s.Cell(1, c).GetString()));
        Assert.Equal(193301061d, s.Cell(2, 1).GetDouble());
        Assert.Equal(73d, s.Cell(2, 3).GetDouble());       // 72,5 → 73
        Assert.True(s.Cell(3, 3).IsEmpty());
        Assert.Equal(64d, s.Cell(4, 3).GetDouble());

        // Aynı dosya sınıf listesi olarak da okunabilmeli (OBİS'ten gelen listeyle aynı düzen)
        var liste = SinifListesiOkuyucu.Oku(new MemoryStream(bayt));
        Assert.Equal(3, liste.Ogrenciler.Count);
    }

    [Fact]
    public void ExcelDegilseAnlasilirHataVerir()
    {
        using var akis = new MemoryStream(Encoding.UTF8.GetBytes("bu bir excel değil"));
        var sonuc = SinifListesiOkuyucu.Oku(akis);
        Assert.Empty(sonuc.Ogrenciler);
        Assert.Contains(sonuc.Uyarilar, u => u.Contains(".xlsx"));
    }
}
