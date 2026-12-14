using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Services;
using SinavAnaliz.Services.Bologna;
using SinavAnaliz.Services.Sinavlar;

namespace SinavAnaliz.Tests;

/// <summary>Örnek HTML'ler bolognayeni.selcuk.edu.tr sayfalarının yapısından kısaltılarak alındı.</summary>
public class BolognaOkuyucuTestleri
{
    private const string DersListesi = """
        <table><tbody>
          <tr><td class="course-code"> 3301158 </td><td><a href="#" class="course-detail-trigger" data-hash="abc123">LİNEER CEBİR</a></td></tr>
          <tr><td class="course-code">3301354</td><td><a href="#" class="course-detail-trigger" data-hash="def456">VERİ YAPILARI</a></td></tr>
          <tr><td class="course-code">3301999</td><td>Bağlantısız satır</td></tr>
        </tbody></table>
        """;

    private const string DersAyrintisi = """
        <table class="table">
          <tr class="bg-light"><th>Ders Adı</th><td colspan="2"> LİNEER CEBİR </td><td><a href="/export_syllabus">PDF</a></td></tr>
          <tr class="bg-light"><th>Dönem</th><th>Dersin Kodu</th><th>Teorik Saati / Uygulama Saati</th><th>Dersin AKTS (ECTS)</th></tr>
          <tr><td> 1 </td><td> 3301158 </td><td> 3 / 0 </td><td> 6 </td></tr>
          <tr><th>Dersin Dili</th><td>Türkçe</td></tr>
        </table>
        <div class="mb-4">
          <div class="bg-light border p-2 text-uppercase">Ders Öğrenim Çıktıları</div>
          <table class="table"><thead><tr><th>NO</th><th>DERS ÖĞRENİM ÇIKTILARI</th></tr></thead>
            <tbody>
              <tr><td> 1 </td><td><div> Matrislerle   işlem yapar. </div><div class="text-muted small">Performs matrix operations.</div></td></tr>
              <tr><td> 2 </td><td>Lineer denklem sistemlerini çözer.</td></tr>
            </tbody></table>
        </div>
        <div class="mb-4">
          <div class="bg-light border p-2">DERS DEĞERLENDİRME SİSTEMİ</div>
          <table class="table"><thead><tr><th rowspan="2">Çalışmalar</th><th colspan="2">Yarıyıl İçi</th><th colspan="2">Yarıyıl Sonu</th></tr>
            <tr><th>Sayı</th><th>Katkı Payı %</th><th>Sayı</th><th>Katkı Payı %</th></tr></thead>
            <tbody>
              <tr><td>Ara Sınav</td><td>1</td><td>40</td><td>0</td><td>0</td></tr>
              <tr><td>Final</td><td>0</td><td>0</td><td>1</td><td>60</td></tr>
              <tr><td>Toplam</td><td>1</td><td>40</td><td>1</td><td>60</td></tr>
            </tbody></table>
        </div>
        <div class="mb-4">
          <div class="bg-light border p-2">Ders Öğretim Üyeleri</div>
          <table class="table"><thead><tr><th>Görevi</th><th>Adı Soyadı</th></tr></thead>
            <tbody><tr><td> Koordinatör </td><td> AYŞE YILMAZ </td></tr></tbody></table>
        </div>
        """;

    [Fact]
    public void DersPlanindanKodVeAnahtarOkunur()
    {
        var plan = BolognaOkuyucu.DersListesiniOku(DersListesi);
        Assert.Equal(2, plan.Count);
        Assert.Equal("abc123", plan["3301158"]);
        Assert.Equal("def456", plan["3301354"]);
    }

    [Fact]
    public void DersAyrintisiOkunur()
    {
        var d = BolognaOkuyucu.DersAyrintisiniOku(DersAyrintisi);

        Assert.Equal("3301158", d.Kod);
        Assert.Equal("LİNEER CEBİR", d.Ad);
        Assert.Equal(6, d.Akts);
        Assert.Equal("Türkçe", d.Dil);
        Assert.Equal("AYŞE YILMAZ", d.Koordinator);
        Assert.Equal(["Matrislerle işlem yapar.", "Lineer denklem sistemlerini çözer."], d.Ciktilar);
        Assert.Equal(2, d.Degerlendirme.Count); // "Toplam" satırı alınmaz
        Assert.Equal(new BolognaDegerlendirme("Final", 0, 0, 1, 60), d.Degerlendirme[1]);
    }

    [Fact]
    public void YapisiDegismisSayfaHataVerir() =>
        Assert.Throws<FormatException>(() => BolognaOkuyucu.DersAyrintisiniOku("<html><body>Bakım çalışması</body></html>"));

    [Theory]
    [InlineData("teknoloji_fakultesi-bilgisayar_muhendisligi", "teknoloji_fakultesi-bilgisayar_muhendisligi")]
    [InlineData("https://bolognayeni.selcuk.edu.tr/Teknoloji_Fakultesi-Bilgisayar_Muhendisligi/dersler", "teknoloji_fakultesi-bilgisayar_muhendisligi")]
    [InlineData("  ", null)]
    [InlineData("bilgisayar muhendisligi", null)]
    public void ProgramAdresiCozulur(string girdi, string? beklenen) =>
        Assert.Equal(beklenen, BolognaServisi.ProgramAdresiniCoz(girdi));

    [Fact]
    public async Task AktarimVarOlanCiktiyiTekrarlamazVeDegistirmez()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.OgrenmeCiktilari.Add(new OgrenmeCiktisi { DersAcilisId = 1, SiraNo = 1, Aciklama = "Matrislerle işlem yapar" });
        await db.SaveChangesAsync();
        var servis = new OgrenmeCiktisiServisi(db, new IslemKaydiServisi(db));

        var eklenen = await servis.BolognaCiktilariniEkleAsync(1, ["MATRİSLERLE  işlem yapar.", "Lineer denklem sistemlerini çözer."], 1);
        var ikinci = await servis.BolognaCiktilariniEkleAsync(1, ["Lineer denklem sistemlerini çözer."], 1);

        Assert.Equal(1, eklenen);
        Assert.Equal(0, ikinci);
        var ciktilar = await db.OgrenmeCiktilari.OrderBy(c => c.SiraNo).Select(c => c.Aciklama).ToListAsync();
        Assert.Equal(["Matrislerle işlem yapar", "Lineer denklem sistemlerini çözer."], ciktilar);
    }

    [Fact]
    public async Task SiralamaKaldirilanlarinNumarasinaDokunmaz()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.OgrenmeCiktilari.AddRange(
            new OgrenmeCiktisi { Id = 1, DersAcilisId = 1, SiraNo = 1, Aciklama = "A" },
            new OgrenmeCiktisi { Id = 2, DersAcilisId = 1, SiraNo = 2, Aciklama = "Kaldırılan", KaldirilmaTarihi = DateTime.Now },
            new OgrenmeCiktisi { Id = 3, DersAcilisId = 1, SiraNo = 3, Aciklama = "B" },
            new OgrenmeCiktisi { Id = 4, DersAcilisId = 1, SiraNo = 4, Aciklama = "C" });
        await db.SaveChangesAsync();
        var servis = new OgrenmeCiktisiServisi(db, new IslemKaydiServisi(db));

        Assert.True((await servis.SiralaAsync(1, [4, 1, 3], 1)).Basarili);
        Assert.False((await servis.SiralaAsync(1, [4, 1], 1)).Basarili);   // eksik liste: sayfa eski

        var sira = await db.OgrenmeCiktilari.OrderBy(c => c.SiraNo).Select(c => c.Aciklama + c.SiraNo).ToListAsync();
        Assert.Equal(["C1", "Kaldırılan2", "A3", "B4"], sira);
    }

    [Fact]
    public async Task BolognaPlaniEksikleriEklerSirayiDuzeltirHocanınkiniSonaBirakir()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.OgrenmeCiktilari.AddRange(
            new OgrenmeCiktisi { Id = 1, DersAcilisId = 1, SiraNo = 1, Aciklama = "Üçüncü çıktı." },
            new OgrenmeCiktisi { Id = 2, DersAcilisId = 1, SiraNo = 2, Aciklama = "Hocanın eklediği" },
            new OgrenmeCiktisi { Id = 3, DersAcilisId = 1, SiraNo = 3, Aciklama = "Birinci çıktı" });
        await db.SaveChangesAsync();
        var servis = new OgrenmeCiktisiServisi(db, new IslemKaydiServisi(db));
        string[] bologna = ["1. Birinci çıktı", "İkinci çıktı", "Üçüncü çıktı"];

        var plan = await servis.BolognaPlaniAsync(1, bologna);
        Assert.Equal([(3, 3, 1), (0, 0, 2), (1, 1, 3), (2, 2, 4)],
            plan.Select(x => (x.CiktiId ?? 0, x.EskiNo ?? 0, x.YeniNo)));

        Assert.Equal((1, 3), await servis.BolognaPlaniniUygulaAsync(1, bologna, 1));
        Assert.Equal((0, 0), await servis.BolognaPlaniniUygulaAsync(1, bologna, 1));   // ikinci kez: değişiklik yok
        var sira = await db.OgrenmeCiktilari.OrderBy(c => c.SiraNo).Select(c => c.Aciklama).ToListAsync();
        Assert.Equal(["Birinci çıktı", "İkinci çıktı", "Üçüncü çıktı.", "Hocanın eklediği"], sira);
    }
}

public class BolognaHesapTestleri
{
    [Theory]
    [InlineData("DR. ÖĞR. ÜYESİ SEMA SERVİ", "Dr. Öğr. Üyesi", "Sema Servi")]
    [InlineData("Prof. Dr. Ahmet Çağrı KILIÇ", "Prof. Dr.", "Ahmet Çağrı Kılıç")]
    [InlineData("ÖĞR. GÖR. İSMAİL AKIN", "Öğr. Gör.", "İsmail Akın")]
    [InlineData("Ayşe Yılmaz", null, "Ayşe Yılmaz")]
    [InlineData("DOÇ.DR. ADEM GÖLCÜK", "Doç. Dr.", "Adem Gölcük")]
    [InlineData("ARŞ.GÖR.DR. MUSA DOĞAN", "Arş. Gör. Dr.", "Musa Doğan")]
    [InlineData("DR. ÖĞRETİM ÜYESİ SEMA  SERVİ", "Dr. Öğretim Üyesi", "Sema Servi")]
    public void Koordinator_unvan_ve_ada_ayrilir(string koordinator, string? unvan, string ad)
    {
        Assert.Equal((unvan, ad), BolognaHesapServisi.Ayir(koordinator));
    }

    [Theory]
    [InlineData("Sema Servi", "sema.servi@selcuk.edu.tr")]
    [InlineData("Ahmet Çağrı Kılıç", "ahmet.kilic@selcuk.edu.tr")]
    [InlineData("İsmail Akın", "ismail.akin@selcuk.edu.tr")]
    [InlineData("Ömer Şükrü Güneş", "omer.gunes@selcuk.edu.tr")]
    public void Eposta_addan_onerilir(string ad, string eposta)
    {
        Assert.Equal(eposta, BolognaHesapServisi.EpostaOner(ad));
    }

    private sealed class SahteBologna(string html) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(html) });
    }

    [Fact]
    public async Task Hesabi_olanlar_eposta_ya_da_adla_ayrilir()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Bolumler.Add(new Bolum { Id = 1, Ad = "Bilgisayar", BolognaAdresi = "teknoloji_fakultesi-bilgisayar_muhendisligi" });
        db.Users.AddRange(
            new Kullanici { Id = 1, AdSoyad = "Başka Biri", Email = "sema.servi@selcuk.edu.tr", UserName = "a" },
            new Kullanici { Id = 2, AdSoyad = "İsmail Akın", Email = "iakin@selcuk.edu.tr", UserName = "b" });
        await db.SaveChangesAsync();
        const string plan = """
            <div class="card-header">1. Sınıf</div><div class="bg-light">Güz Dönemi</div><table>
            <tr><td class="course-code">3301101</td><td>A DERSİ</td><td>DR. ÖĞR. ÜYESİ SEMA SERVİ</td><td>5</td><td>Zorunlu</td><td>Türkçe</td></tr>
            <tr><td class="course-code">3301102</td><td>B DERSİ</td><td>ÖĞR. GÖR. İSMAİL AKIN</td><td>5</td><td>Zorunlu</td><td>Türkçe</td></tr>
            <tr><td class="course-code">3301103</td><td>C DERSİ</td><td>PROF. DR. ÖMER ŞÜKRÜ GÜNEŞ</td><td>5</td><td>Zorunlu</td><td>Türkçe</td></tr>
            <tr><td class="course-code">3301104</td><td>D DERSİ</td><td>PROF. DR. ÖMER ŞÜKRÜ GÜNEŞ</td><td>5</td><td>Seçmeli</td><td>Türkçe</td></tr>
            <tr><td class="course-code">3301105</td><td>E DERSİ</td><td></td><td>5</td><td>Seçmeli</td><td>Türkçe</td></tr>
            </table>
            """;
        var http = new HttpClient(new SahteBologna(plan)) { BaseAddress = new Uri(BolognaServisi.SiteAdresi) };
        var (adaylar, hata) = await new BolognaHesapServisi(db, new BolognaServisi(http)).OnizleAsync(1);

        Assert.Null(hata);
        Assert.Equal(3, adaylar!.Count);
        var yeni = Assert.Single(adaylar, a => a.MevcutEposta == null);
        Assert.Equal(("Prof. Dr.", "Ömer Şükrü Güneş", "omer.gunes@selcuk.edu.tr"), (yeni.Unvan, yeni.AdSoyad, yeni.OnerilenEposta));
        Assert.Equal(["3301103", "3301104"], yeni.Dersler);
        Assert.Equal("Bu e-postayla hesap var", adaylar.Single(a => a.AdSoyad == "Sema Servi").MevcutNedeni);
        Assert.Equal("iakin@selcuk.edu.tr", adaylar.Single(a => a.AdSoyad == "İsmail Akın").MevcutEposta);
    }
}

/// <summary>Yeni site açılmadığında eski siteden (bologna.selcuk.edu.tr) okuma. HTML'ler eski sitenin yapısından kısaltıldı.</summary>
public class EskiBolognaTestleri
{
    private const string EskiPlan = """
        <table id="dynamic-table2"><thead><tr><th colspan="8"> Dönem 1 </th></tr>
          <tr><th>Dersin Kodu</th><th>Ders Adı</th><th>Dersin AKTS (ECTS)</th><th>Tür </th><th>Koordinatör Adı </th></tr></thead>
          <tbody><tr><td><b>3301151</b></td><td><a href="" onclick="sDgetir('38467')"> MATEMATİK-1 </a></td><td><b>6</b></td>
            <td><label>Normal Ders (Zorunlu)</label></td><td> DR. ÖĞRETİM ÜYESİ SEMA  SERVİ </td></tr></tbody></table>
        <table><thead><tr><th colspan="8"> Dönem 4 </th></tr></thead>
          <tbody><tr><td><b>3301354</b></td><td><a href="" onclick="sDgetir('40001')">VERİ YAPILARI</a></td><td><b>5</b></td>
            <td><label>Seçmeli Ders</label></td><td>ÖĞR.GÖR. BAHAR KUNUL</td></tr></tbody></table>
        """;

    private const string EskiAyrinti = """
        <table><thead><tr><td>Ders Adı</td><td colspan="3"> MATEMATİK-1 </td></tr>
          <tr><td> Dönem </td><td> Dersin Kodu </td><td> Teorik Saati / Uygulama Saati </td><td>Dersin AKTS (ECTS)</td></tr></thead>
          <tbody><tr><td><span>1</span></td><td><span>3301151</span></td><td><span>4 / 0</span></td><td><span>6</span></td></tr></tbody></table>
        <table><tbody><tr><td><span>Dersin Dili</span></td><td> TÜRKÇE </td></tr><tr><td><span>Dersin Amacı</span></td><td> Temel matematik. </td></tr></tbody></table>
        <table><thead><tr><th colspan="8"> DERS ÖĞRETİM ÜYELERİ </th></tr><tr><th>Öğretim Üye Tipi</th><th>Adı Soyadı</th></tr></thead>
          <tbody><tr><td> Öğretim Elemanı </td><td> DR. ÖĞRETİM ÜYESİ SEMA SERVİ </td></tr><tr><td> Koordinatör </td><td> DR. ÖĞRETİM ÜYESİ SEMA SERVİ </td></tr></tbody></table>
        <table><thead><tr><th colspan="8"> DERS DEĞERLENDİRME SİSTEMİ </th></tr><tr><th rowspan="2">DERS DEĞERLENDİRME SİSTEMİ</th><th colspan="2">ARA SINAV</th><th colspan="2">FINAL</th></tr></thead>
          <tbody><tr><td><label>Ara Sınav </label></td><td> 1 </td><td>40</td><td> 0 </td><td>0</td></tr><tr><td><label>Final</label></td><td> 0 </td><td>0</td><td> 1 </td><td>60</td></tr></tbody></table>
        <table><thead><tr><th colspan="8"> DERS ÖĞRENİM ÇIKTILARI </th></tr><tr><th>NO</th><th>ÖĞRENİM ÇIKTI</th><th>KATKISI</th></tr></thead>
          <tbody><tr><td>D.Ö.Ç.1</td><td>Temel sayı kümelerini tanımlayabilme</td><td>İyi</td></tr><tr><td>D.Ö.Ç.2</td><td>Fonksiyonların limitlerini bulabilme</td><td>Çok İyi</td></tr></tbody></table>
        """;

    [Fact]
    public void Eski_ders_plani_okunur()
    {
        var plan = BolognaOkuyucu.EskiDersPlaniniOku(EskiPlan);
        Assert.Equal(2, plan.Count);
        Assert.Equal(new BolognaPlanDersi("3301151", "MATEMATİK-1", 1, false, true, 6, "DR. ÖĞRETİM ÜYESİ SEMA SERVİ", null, "38467"), plan[0]);
        Assert.Equal((2, true, false, "40001"), (plan[1].Sinif, plan[1].Bahar, plan[1].Zorunlu, plan[1].Anahtar));   // Dönem 4 = 2. sınıf bahar
    }

    [Fact]
    public void Eski_ders_ayrintisi_okunur()
    {
        var d = BolognaOkuyucu.EskiDersAyrintisiniOku(EskiAyrinti);
        Assert.Equal(("3301151", "MATEMATİK-1", 6, "TÜRKÇE", "DR. ÖĞRETİM ÜYESİ SEMA SERVİ", "Temel matematik."), (d.Kod, d.Ad, d.Akts, d.Dil, d.Koordinator, d.Amac));
        Assert.Equal(["Temel sayı kümelerini tanımlayabilme", "Fonksiyonların limitlerini bulabilme"], d.Ciktilar);
        Assert.Equal(new BolognaDegerlendirme("Final", 0, 0, 1, 60), d.Degerlendirme[1]);
    }

    [Theory]
    [InlineData("teknoloji_fakultesi-bilgisayar_muhendisligi", "teknoloji-bilgisayar_muhendisligi-bilgisayar_muhendisligi-lisans")]
    [InlineData("muhendislik_fakultesi-elektrik_elektronik_muhendisligi", "muhendislik-elektrik_elektronik_muhendisligi-elektrik_elektronik_muhendisligi-lisans")]
    public void Eski_program_adresi_turetilir(string yeni, string eski) => Assert.Equal(eski, BolognaServisi.EskiProgramAdresi(yeni));

    /// <summary>Yeni site sertifika/bağlantı hatası verir; eski site cevap verir.</summary>
    private sealed class YalnizEskiSite(string plan, string ayrinti) : HttpMessageHandler
    {
        public List<string> Istekler { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c)
        {
            Istekler.Add(r.RequestUri!.ToString());
            if (r.RequestUri!.Host == "bolognayeni.selcuk.edu.tr") throw new HttpRequestException("Sertifika geçersiz");
            var icerik = r.RequestUri.AbsolutePath.Contains("IDersAyrinti") ? ayrinti : plan;
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(icerik) });
        }
    }

    [Fact]
    public async Task Yeni_site_acilmazsa_eski_siteden_okunur()
    {
        var site = new YalnizEskiSite(EskiPlan, EskiAyrinti);
        var bologna = new BolognaServisi(new HttpClient(site) { BaseAddress = new Uri(BolognaServisi.SiteAdresi) });

        var (plan, hata) = await bologna.DersPlaniGetirAsync("teknoloji_fakultesi-bilgisayar_muhendisligi");
        Assert.Null(hata);
        Assert.Equal(2, plan!.Count);

        var (ders, hata2) = await bologna.DersGetirAsync("teknoloji_fakultesi-bilgisayar_muhendisligi", "3301151");
        Assert.Null(hata2);
        Assert.Equal(2, ders!.Ciktilar.Count);
        Assert.Contains(site.Istekler, u => u.Contains("IDersAyrinti?id=38467") && u.Contains("programId=teknoloji-bilgisayar_muhendisligi-bilgisayar_muhendisligi-lisans"));
        Assert.Single(site.Istekler, u => u.Contains("bolognayeni"));   // yeni site bir kez denenir, sonra hep eski site
    }

    private static string BuDosya([System.Runtime.CompilerServices.CallerFilePath] string yol = "") => yol;

    private sealed class HicbirSiteAcilmaz : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c) =>
            throw new HttpRequestException("Bağlantı reddedildi");
    }

    /// <summary>
    /// İki site de açılmazsa depodaki kayıtlı kopyadan (tools/bologna_kopya_kaydet.py ile üretilen) okunur.
    /// Gerçek kopyayı kullanır: Python betiğinin dosya adlandırması ile C# tarafının aynı olduğunu da doğrular.
    /// </summary>
    [Fact]
    public async Task Siteler_acilmazsa_kayitli_kopyadan_okunur()
    {
        var klasor = new DirectoryInfo(Path.GetDirectoryName(BuDosya())!);   // testler başka klasöre derlenebildiği için kaynak dosyadan
        while (klasor != null && !Directory.Exists(Path.Combine(klasor.FullName, "src", "SinavAnaliz.Web", "BolognaKopya"))) klasor = klasor.Parent;
        Assert.NotNull(klasor);
        BolognaServisi.KopyaKlasoru = Path.Combine(klasor!.FullName, "src", "SinavAnaliz.Web", "BolognaKopya");
        try
        {
            var bologna = new BolognaServisi(new HttpClient(new HicbirSiteAcilmaz()) { BaseAddress = new Uri(BolognaServisi.SiteAdresi) });
            var (plan, hata) = await bologna.DersPlaniGetirAsync("teknoloji_fakultesi-bilgisayar_muhendisligi");
            Assert.Null(hata);
            Assert.True(plan!.Count > 50);
            Assert.NotNull(bologna.KopyaTarihi);

            var (ders, hata2) = await bologna.DersGetirAsync("teknoloji_fakultesi-bilgisayar_muhendisligi", plan[0].Kod);
            Assert.Null(hata2);
            Assert.Equal(plan[0].Kod, ders!.Kod);
        }
        finally { BolognaServisi.KopyaKlasoru = null; }
    }
}
