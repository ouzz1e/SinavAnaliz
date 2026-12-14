# Sınav Değerlendirme ve Analiz Sistemi

**Sınav Değerlendirme ve Analiz Sistemi** (kod adı: SinavAnaliz) — Selçuk Üniversitesi Teknoloji Fakültesi, BMU projesi.

Öğretim elemanı sınıf listesini, optik okuyucu dosyasını (ya da açık uçlu sınavın puanlarını) ve soru kitapçığını yükler;
sistem puanlar, soruları dersin öğrenme çıktılarıyla eşleştirir, hangi çıktıda öğrencilerin yetersiz kaldığını gösterir,
dönem sonu notunu hesaplar ve Ölçme ve Değerlendirme Yönergesi Madde 5(6)'nın istediği sınav raporunu üretir. Rapor
öğretim elemanınca **Bölüm Başkanlığına gönderilir**; bölüm başkanı inceler ya da revizyon ister.

**Canlı sistem:** <https://selcuk-sds.runasp.net>

## Roller

| Rol | Yapabildikleri | Yapamadıkları |
|---|---|---|
| **Dekanlık** | Dönem açma, kapatma ve arşivleme; bölüm ekleme ve Bologna adresi; bölüm başkanı ve öğretim elemanı hesapları; optik form ana şablonu; harf notu aralıkları, grup katkıları (%40/%60), ÖÇ eşiği, bonus sınırı. Kurallar fakültedeki bütün bölümlere uygulanır. | Ders içeriği, not girişi. Taslak raporlar. |
| **Bölüm Başkanlığı** | Kendi bölümünün derslerini **Bologna'dan aktarma** (kod, ad, yarıyıl, tür, AKTS, öğrenme çıktıları, koordinatör) ve güncelleme kontrolü; dersleri dönemde açma; ders–öğretim elemanı eşleştirme; bölümün öğretim elemanı hesapları ve şifre talepleri; gönderilen raporları inceleme / revizyon isteme; kesinleşmiş dersin kilidini açma. | Başka bölümün yönetimi; dekanlık kuralları; gönderilmemiş raporlar. |
| **Öğretim Elemanı** | Yalnızca kendi dersleri: sınav girişi (optik, cevap anahtarı, kitapçıklar), öğrenme çıktısı eşleştirme, not bileşenleri (proje, ödev, kısa sınav) ve bonus, raporlar, genel değerlendirme, "Bölüm Başkanlığına Gönder"; derse **yardımcı öğretim elemanı** atama. | Başka derslerin verileri; yönetim ekranları. |
| **Yardımcı öğretim elemanı** | Atandığı derste sınav ve değerlendirme işlemleri (öğretim elemanıyla aynı); işlemleri kendi adıyla kaydedilir. | Atanmadığı dersler; dersi kesinleştirme. |
| **Bilgi İşlem Yöneticisi** | Dekanlık ve bilgi işlem hesapları, yönetici şifre sıfırlama, fakülteler, yapay zekâ servisinin API anahtarı. | Akademik veriler (ders, not, rapor). |

Yetkiler yalnızca menüde gizlenmez: her istek sunucuda rol ve kapsam (fakülte / bölüm / ders) kontrolünden geçer.
Bütün işlemler **işlem kayıtlarına** (kullanıcı, işlem, ders, tarih, eski → yeni değer) yazılır; dekan fakültenin, bölüm
başkanı bölümün, öğretim elemanı kendisinin ve yardımcılarının kayıtlarını görür, filtreler ve Excel olarak indirir.

## Teknolojiler

| Katman | Kullanılan |
|---|---|
| Uygulama | ASP.NET Core MVC (.NET 10), Razor, Bootstrap 5, Chart.js |
| Veri | SQL Server, Entity Framework Core 10 (code-first, migration'lar açılışta otomatik uygulanır) |
| Kimlik | ASP.NET Core Identity (rol tabanlı), Data Protection |
| Belgeler | ClosedXML (Excel), PdfPig (PDF metni), DocumentFormat.OpenXml (Word) |
| Entegrasyonlar | Selçuk Bologna (AngleSharp ile HTML okuma), Google Gemini (REST) |
| Test | xUnit, EF Core InMemory |

## Yerelde çalıştırma

Gereksinimler: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) ve SQL Server Express (ya da LocalDB).
Başka bir araç ya da ayar gerekmez; migration'lar açılışta otomatik uygulanır.

```bash
git clone https://github.com/ouzz1e/SinavAnaliz.git
cd SinavAnaliz
dotnet run --project src/SinavAnaliz.Web --launch-profile http
```

Tarayıcıda <http://localhost:5080>. İlk açılışta `SinavAnaliz` veritabanı ve demo verisi oluşturulur; demo hesapların
şifreleri **konsola bir kez yazılır** (`[Demo hesap] hoca@selcuk.edu.tr  sifre: …`). SQL Server Express yoksa
`appsettings.json` içindeki bağlantıyı `Server=(localdb)\\MSSQLLocalDB;Database=SinavAnaliz;Trusted_Connection=True;MultipleActiveResultSets=true` yapın.

**Tanıtım turu:** giriş ekranındaki "Sistemi tanıyın" bağlantısı (<http://localhost:5080/Tanitim>). Giriş gerektirmez,
veritabanından bir şey okumaz; bütün veriler örnektir.

### Demo verisi (yalnızca geliştirme ortamı)

`appsettings.Development.json` içinde `Tohum:DemoVeri = true` olduğu için yerelde örnek fakülte, bölüm, dönemler, ders,
öğrenciler ve sınavlar oluşturulur. Demo hesaplar: `yonetici@` (Bilgi İşlem), `dekan@`, `bolumbaskani@`, `hoca@`
(hepsi `@selcuk.edu.tr`). **Şifreler depoda tutulmaz:** user-secrets'ta verilmemişse ilk açılışta rastgele üretilip konsola
yazılır. Kalıcı şifre vermek için (sıra dosyadaki sırayla aynı):

```bash
dotnet user-secrets set "Tohum:Kullanicilar:0:Sifre" "<şifre>" --project src/SinavAnaliz.Web
```

Şifreler veritabanı ilk oluşturulurken kullanılır; sıfırdan başlamak için `SinavAnaliz` veritabanını silip uygulamayı
yeniden çalıştırın.

Canlı ortamda demo verisi **yoktur** (aşağıya bakın).

## Yapılandırma

| Anahtar | Açıklama |
|---|---|
| `ConnectionStrings:Varsayilan` | SQL Server bağlantısı. Canlıda ortam değişkeni `ConnectionStrings__Varsayilan` ile verilir. |
| `Tohum:DemoVeri` | `true` yalnızca yerelde. Canlıda `false` (`appsettings.Production.json`). |
| `Tohum:Fakulte`, `Tohum:Bolumler` | Canlı kurulumda oluşturulacak fakülte ve bölümler (Bologna adresiyle). |
| `Tohum:Kullanicilar` | İlk hesaplar (Bilgi İşlem, Dekanlık, Bölüm Başkanlığı). E-postalar `appsettings.Production.json`'da, **şifreleri ortam değişkeniyle** verilir: `Tohum__Kullanicilar__0__Sifre`, `…__1__Sifre`, `…__2__Sifre`. Bu hesaplar ilk girişte şifrelerini değiştirmek zorundadır. |
| `YapayZeka:ApiAnahtari` *(isteğe bağlı)* | Gemini API anahtarı. Önerilen yol Bilgi İşlem ekranından girmektir (veritabanında şifreli saklanır). |
| `YapayZeka:Model` *(isteğe bağlı)* | Varsayılan `gemini-3.5-flash-lite`. |

Data Protection anahtarları `src/SinavAnaliz.Web/App_Data/anahtarlar` klasöründe tutulur (depoya girmez). Bu klasör
silinirse kayıtlı yapay zekâ anahtarı çözülemez; Bilgi İşlem anahtarı yeniden girer.

**Depoda hiçbir anahtar ya da gerçek şifre yoktur.** API anahtarı, veritabanı şifresi ve ilk hesap şifreleri yalnızca
user-secrets (yerel), ortam değişkenleri (canlı) ya da Bilgi İşlem ekranı (şifreli) üzerinden verilir.

## Entegrasyonlar

**Selçuk Bologna** (`bolognayeni.selcuk.edu.tr`). Bölümün Bologna adresi (ör. `teknoloji_fakultesi-bilgisayar_muhendisligi`)
Dekanlık ekranından girilir. Bölüm başkanı "Bologna'dan aktar" ekranında bölümün ders planını görür: her ders için kod,
ad, sınıf, yarıyıl, zorunlu/seçmeli, AKTS ve koordinatör gelir; katalogdaki derslerle karşılaştırılıp **yeni / değişmiş /
güncel** olarak işaretlenir. Seçilen dersler kataloğa eklenir, istenirse aktif dönemde açılır, öğrenme çıktıları ders
sayfasından çekilir ve koordinatörün adı sistemdeki bir hesapla eşleşirse eğitmen olarak atanır (eşleşmezse bölüm başkanı
atar). Öğretim elemanı ders sayfasındaki "Bologna'dan getir" ile çıktıları ve sırasını sonradan güncelleyebilir.

Yeni Bologna sitesi açılmazsa eski siteden (`bologna.selcuk.edu.tr`) okunur. Bologna sunucusu yurt dışındaki/bulut
sunucularından gelen bağlantıları reddedebildiği için uygulamayla birlikte kayıtlı bir kopya da yayımlanır
(`src/SinavAnaliz.Web/BolognaKopya`, Teknoloji Fakültesi bölümleri); iki site de açılmazsa bu kopya kullanılır. Kopyayı
Türkiye'deki bir bilgisayarda yenilemek için: `python tools/bologna_kopya_kaydet.py`.

**Google Gemini.** Kullanıldığı yerler: soru kitapçığından cevap anahtarı ve soru metinleri; B/C/D kitapçıklarının soru ve
şık sırası eşlemesi; soru–öğrenme çıktısı eşleştirme önerisi; sınavın genel değerlendirme taslağı. Yapay zekânın her önerisi **önce ekranda gösterilir ve öğretim
elemanı kaydedene kadar hiçbir değerlendirmede kullanılmaz.** Servis tanımlı değilse ya da yanıt vermezse aynı işlemler
elle yapılır (anahtar elle ya da optik dosyasından, eşleme tablodan/yapıştırarak, değerlendirme metni elle ya da kural tabanlı
taslakla).

## Canlıya alma (MonsterASP.NET)

1. MonsterASP panelinde bir web sitesi ve bir MS SQL veritabanı (collation `Turkish_CI_AS`) oluşturun.
2. Yayın paketini hazırlayın (sunucuda .NET 10 kurulu olması gerekmez):
   `dotnet publish src/SinavAnaliz.Web -c Release -r win-x64 --self-contained true -o yayin`
3. `yayin/web.config` içindeki `<aspNetCore>` öğesine ortam değişkenlerini ekleyin (bu dosya depoya eklenmez):
   `ASPNETCORE_ENVIRONMENT=Production`, `ConnectionStrings__Varsayilan=<panelin verdiği bağlantı>`,
   `Tohum__Kullanicilar__0__Sifre`, `Tohum__Kullanicilar__1__Sifre`, `Tohum__Kullanicilar__2__Sifre` (geçici şifreler;
   en az 8 karakter, rakam içeren; hesabın adını, e-postasını ya da yaygın kelimeleri içermeyen).
4. `yayin` klasörünün içeriğini FTP ile sitenin köküne (`wwwroot`) yükleyin. Panelde uygulama havuzunu **64 bit** yapın
   (32 bit havuzda `HTTP 500.32` hatası alınır) ve ücretsiz SSL sertifikasını etkinleştirin.
5. Siteyi açın: migration'lar uygulanır, Teknoloji Fakültesi / Bilgisayar Mühendisliği ve üç ilk hesap oluşturulur.
   Demo verisi oluşmaz. Açılış hatası olursa `logs/stdout_*.log` dosyasına bakın.
6. Bilgi İşlem hesabıyla girip şifreyi değiştirin, Yapay zekâ servisi ekranından Gemini anahtarını girin.
7. Dekanlık hesabıyla dönemi açın; Bölüm Başkanlığı hesabıyla dersleri Bologna'dan aktarın ve öğretim elemanı hesaplarını açın.

## Hesaplar ve şifreler

- Yönetici yeni hesap açtığında ya da şifre sıfırladığında sistem **geçici şifre** üretir; kullanıcı ilk girişte değiştirmek
  zorundadır.
- Şifre en az 8 karakter ve rakam içermeli; yaygın şifreler (12345678, sifre123, selcuk42…), ardışık / tekrarlı karakterler
  ve kullanıcının kendi adı ya da e-postası kabul edilmez.
- Şifresini unutan kullanıcı talep oluşturur; bağlı olduğu yönetici (bölüm başkanı / dekanlık / bilgi işlem) onaylayınca
  yeni şifresini kendisi belirler.

## Proje yapısı

```
src/
  SinavAnaliz.Domain     Varlıklar ve enum'lar
  SinavAnaliz.Data       AppDbContext, Migrations, başlangıç verisi (VeriTohumlayici)
  SinavAnaliz.Services   İş kuralları: yetki, puanlama, analiz, dönem sonu, rapor, Bologna, yapay zekâ, dosya okuma
  SinavAnaliz.Web        MVC — Controllers / Views / ViewModels; Areas/Yonetim: dekanlık, bölüm başkanlığı, bilgi işlem
tests/
  SinavAnaliz.Tests      xUnit testleri
docs/                    Araştırma, veritabanı, düzeltmeler, kılavuzlar
docs/ornek-dosyalar/     Örnek optik .txt ve OBİS sınıf listeleri (gerçek veri değil)
```

## Testler

```bash
dotnet test
```

## Dokümanlar

| Doküman | İçerik |
|---|---|
| [docs/01-Arastirma.md](docs/01-Arastirma.md) | Yönerge, formüller, teknoloji kararları |
| [docs/03-Veritabani.md](docs/03-Veritabani.md) | ER diyagramı ve tablolar |
| [docs/06-Duzeltmeler.md](docs/06-Duzeltmeler.md) | Son kontrollerde bildirilen eksiklikler: tespit – düzeltme – son durum |
| [docs/kilavuz/](docs/kilavuz) | Rol kılavuzları (PDF): Dekanlık, Bölüm Başkanlığı, Öğretim Elemanı, Yardımcı, Bilgi İşlem |
