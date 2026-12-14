# Son kontroller: yapılan düzeltmeler

"BMU Proje Son Kontroller ve Teslim Gereksinimleri" belgesindeki her madde için tespit edilen eksiklik, yapılan düzeltme
ve son durum. Ekran adları uygulamadaki menü adlarıdır.

## 1. Rol ve yetki düzeni

| Tespit edilen eksiklik | Yapılan düzeltme | Son durum |
|---|---|---|
| Yönetim işlerinin neredeyse tamamı tek bir "Sistem Yöneticisi" rolündeydi; dönem, ders, kullanıcı ve optik form aynı kişideydi. | Roller hocanın tarif ettiği hiyerarşiye göre yeniden dağıtıldı: Dekanlık, Bölüm Başkanlığı, Öğretim Elemanı (ve yardımcısı), isteğe bağlı Bilgi İşlem. Yönetim menüsü role göre gruplandı; her rol yalnızca kendi ekranlarını görür. | Tamamlandı |
| Dönem açma/kapatma yöneticideydi; kapatılan dönem arşivlenmiyordu. | Dönemler ekranı yalnızca Dekanlığa açık; "Kapat ve arşivle" ile kapanan dönemin bütün dersleri salt okunur olur, "Yeniden aç" geri alır. | Tamamlandı |
| Optik form şablonunu yönetici öneriyor, bölüm başkanı onaylıyordu. | Optik form ana şablonunu Dekanlık oluşturur, örnek dosyayla dener ve yürürlüğe alır. | Tamamlandı |
| Harf notu aralıkları, vize/final oranı ve ÖÇ eşiği kodda/tohumda sabitti. | Dekanlık için "Not ve değerlendirme kuralları" ekranı: harf aralıkları (alt sınırlar tekil, en düşük harf 0'dan başlar, katsayılar sıralı), grup katkıları (toplam %100), ÖÇ eşiği, bonus üst sınırı. Kurallar bütün bölümlere uygulanır, değişiklik eski → yeni değeriyle kaydedilir. | Tamamlandı |
| Merkezî kural değişikliği geçmiş notları da değiştiriyordu: kesinleşmiş derslerin ve kapatılmış dönemlerin notları her açılışta güncel kuralla yeniden hesaplanıyordu. | Ders kesinleştirildiğinde ya da Dekanlık dönemi kapattığında o anki kurallar (vize/final oranı, harf aralıkları, ÖÇ eşiği, bonus sınırı) derse sabitlenir; dönem sonu notu ve analiz bu sabit kuralla hesaplanır. Yeni kural yalnızca açık dönemdeki kesinleşmemiş dersleri etkiler. Birim testiyle doğrulandı. | Tamamlandı |
| Bölüm başkanı başka bölümlerin derslerini ve kullanıcılarını görebiliyordu. | Bölüm başkanının ders kataloğu, dönemlik dersler, kullanıcılar ve şifre talepleri kendi bölümüyle sınırlandı; başka bölümün kaydına doğrudan adresle gidildiğinde de sunucu reddeder. | Tamamlandı |
| Bölüm başkanı ve dekan, dersleri öğretim elemanı raporu göndermeden izleyebiliyordu. | Başkası ancak raporu gönderilmiş sınavları görür (madde 11). | Tamamlandı |
| Bazı ekran ve hata mesajları hâlâ "sistem yöneticisi"ne yönlendiriyordu. | Mesajlar yeni rollere göre düzeltildi (ör. optik şablon için Dekanlık, yetki için bağlı yönetici). | Tamamlandı |
| Yetki kontrolü bazı yerlerde yalnızca menüde gizlemeydi. | Her controller rol özniteliğiyle, her kayıt erişimi kapsam kontrolüyle (fakülte / bölüm / ders) korunur. Rol başına erişim uçtan uca denendi: yetkisiz ekranlar "Erişim engellendi" döner. | Tamamlandı |
| Yardımcı öğretim elemanının yetkisi ve izi belirsizdi. | Öğretim elemanı dersine yardımcı atar; yardımcı o derste sınav ve değerlendirme işlemlerini yapar, işlemleri kendi adıyla kaydedilir. Dönem sonunu kesinleştirmek de dahil; yalnızca yardımcı atamak sorumlu öğretim elemanına, kesinleşmiş dersin kilidini açmak bölüm başkanına aittir. | Tamamlandı |
| Giriş sayfasına sınırsız deneme yapılabiliyordu; tarayıcı güvenlik başlıkları yoktu. | Giriş ve şifre sıfırlama isteklerine IP başına 5 dakikada 10 istek sınırı (hesap kilidine ek); `X-Frame-Options`, `X-Content-Type-Options`, `Referrer-Policy` ve `Content-Security-Policy` başlıkları. | Tamamlandı |

## 2. Hesaplar ve şifreler

| Tespit edilen eksiklik | Yapılan düzeltme | Son durum |
|---|---|---|
| Kullanıcıları tek bir yönetici açıyordu. | Her yönetici kendi altındakileri açar: Bilgi İşlem → Dekanlık, Dekanlık → Bölüm Başkanlığı ve öğretim elemanı, Bölüm Başkanlığı → kendi bölümünün öğretim elemanları. Kimse üst ya da yan rol veremez. | Tamamlandı |
| Geçici şifre ve ilk girişte değiştirme zorunluluğu vardı; ancak yaygın şifreler engellenmiyordu. | Şifre kuralına tahmin edilebilir şifre denetimi eklendi: yaygın şifreler (12345678, sifre123, selcuk42…), ardışık (12345, abcde) ve tekrarlı karakterler, kullanıcının adı/e-postası reddedilir. Geçici şifre, ilk giriş, sıfırlama ve şifre değiştirme hepsi bu kurala tabidir. | Tamamlandı |
| Canlıdaki ilk hesapların şifre değiştirme zorunluluğu yoktu. | Canlı kurulumda oluşturulan ilk hesaplar (Bilgi İşlem, Dekanlık, Bölüm Başkanlığı) ilk girişte şifre değiştirmek zorundadır. | Tamamlandı |

## 3. Soru kitapçığı ve cevap anahtarı

| Tespit edilen eksiklik | Yapılan düzeltme | Son durum |
|---|---|---|
| Soru kitapçığı yüklenemiyordu. | Cevap anahtarı adımına "Soru kitapçıkları" bölümü eklendi: kitapçık başına PDF ya da Word (.docx), en fazla 15 MB. Belgenin metni çıkarılıp saklanır; belge sonradan açılabilir. | Tamamlandı |
| Cevap anahtarı yalnızca elle ya da optik dosyasındaki anahtar satırından giriliyordu. | Üçüncü yol eklendi: "Yapay zekâ ile anahtarı ve kitapçık eşlemesini öner". A belgesinden cevap anahtarı ve soru metinleri okunur; belgede işaretli olmayan cevaplar ayrıca uyarı olarak listelenir. | Tamamlandı |
| Anahtar onaylanmadan değerlendirmeye girebilirdi. | Yapay zekâ önerisi **kaydedilmez**; forma "henüz kaydedilmedi" uyarısıyla doldurulur. Öğretim elemanı kontrol edip "Kaydet ve devam et" dediğinde onaylanmış olur, puanlama ancak o zaman yapılır. | Tamamlandı |
| Kitapçık yalnızca çoktan seçmeli sınavda ve yalnızca PDF/Word olarak yüklenebiliyordu. | Açık uçlu sınavın "Sorular" adımına da kitapçık yükleme eklendi; taranmış kitapçık görselleri (JPG/PNG) kabul edilir ve yapay zekâ görseli doğrudan okur. Kitapçık analiz/rapor sayfasından açılabilir (bölüm başkanı dahil). | Tamamlandı |
| Anahtarı kaydetmek onay sayılıyordu; kimin, hangi kaynaktan onayladığı tutulmuyordu. | Formun sonunda "Cevap anahtarını ve kitapçık eşlemesini kontrol ettim, onaylıyorum" kutusu: işaretlenmeden kaydedilemez (sunucu da reddeder); anahtarda değişiklik yapılınca onay kalkar. Kaynak (yapay zekâ / optik / elle, düzeltildiyse belirtilir), onaylayan ve zaman saklanır ve raporda yazılır. | Tamamlandı |

## 4. Yapay zekâ entegrasyonu

| Tespit edilen eksiklik | Yapılan düzeltme | Son durum |
|---|---|---|
| Yapay zekâ servisi bağlı değildi. | Google Gemini REST entegrasyonu. Bilgi İşlem "Yapay zekâ servisi" ekranından anahtarı girer, modeli seçer, bağlantıyı dener, servisi kapatabilir. | Tamamlandı |
| Yapay zekâ yalnızca tek bir işte kullanılıyordu. | Dört yerde kullanılır: soru kitapçığından cevap anahtarı ve soru metinleri; kitapçıklar arası soru ve şık eşlemesi; soru–öğrenme çıktısı eşleştirme önerisi; sınavın genel değerlendirme taslağı. Hepsi öneridir: ekranda gösterilir, öğretim elemanı onaylayınca geçerli olur. | Tamamlandı |
| API anahtarının nerede tutulacağı belirsizdi. | Anahtar veritabanında Data Protection ile şifreli saklanır (ya da ortam değişkeninden okunur); kaynak kodda ve GitHub'da yoktur, kaydedildikten sonra ekranda bir daha gösterilmez. | Tamamlandı |
| Servis çökerse iş durabilirdi. | Bütün yapay zekâ işlemlerinin elle yapılan karşılığı vardır (anahtar elle/optikten, eşleme tablodan/yapıştırarak, değerlendirme elle/kural tabanlı taslakla). Servis yanıt vermezse kullanıcıya Türkçe açıklama gösterilir ve iş elle sürer. | Tamamlandı |

## 5. Bologna entegrasyonu

| Tespit edilen eksiklik | Yapılan düzeltme | Son durum |
|---|---|---|
| Bologna'dan yalnızca bir dersin öğrenme çıktıları çekiliyordu; dersler elle giriliyordu. | Bölüm başkanı için "Bologna'dan aktar" ekranı: bölümün ders planı okunur; kod, ad, sınıf, yarıyıl (güz/bahar), zorunlu/seçmeli, AKTS, dil ve koordinatör gelir. Seçilen dersler kataloğa eklenir, aktif dönemde açılır ve öğrenme çıktıları getirilir. | Tamamlandı |
| Öğretim elemanı ataması elle yapılıyordu. | Bologna koordinatörünün adı sistemdeki tek bir hesapla eşleşirse sorumlu öğretim elemanı olarak atanır; eşleşmezse ekranda "öğretim elemanını siz atayın" yazar ve bölüm başkanı atar. | Tamamlandı |
| Bologna'daki değişiklikler fark edilmiyordu. | Aktarım ekranı her dersi katalogla karşılaştırır: **yeni / değişmiş / güncel**. Değişmiş dersler varsayılan seçilir; ÖÇ'lerin Bologna sırası "Bologna'dan getir" önizlemesinde gösterilerek uygulanır. | Tamamlandı |
| Bologna sunucusu yurt dışı/bulut adreslerinden gelen bağlantıları reddedebildiği için canlı sistemden aktarım yapılamayabilirdi. | Yeni Bologna sitesi açılmazsa eski siteye, o da açılmazsa uygulamayla birlikte yayımlanan kayıtlı kopyaya (Teknoloji Fakültesi 5 bölüm, 445 ders sayfası) düşülür. Kopya `tools/bologna_kopya_kaydet.py` ile yenilenir. | Tamamlandı |

## 6. Örnek sınav kâğıtları

| Tespit edilen eksiklik | Yapılan düzeltme | Son durum |
|---|---|---|
| Rapora eklenecek yüksek / orta / düşük başarılı kâğıtlar seçilemiyordu. | Sınav raporunda her grup için kâğıt sayısı seçilir (0–50). Yüksek ve düşük gruplar üst/alt %27'den, orta grup medyana en yakın öğrencilerden alınır. Her kâğıtta öğrencinin şıkları, puanı, doğru/yanlış/boş sayıları ve soru bazında doğru/yanlış renklendirmesi bulunur. | Tamamlandı |
| İndirilemiyordu. | Rapor yazdırılabilir sayfa olarak açılır (tarayıcıdan PDF); örnek kâğıtlar ayrıca Excel olarak indirilir. | Tamamlandı |

## 7. Not bileşenleri ve bonus

| Tespit edilen eksiklik | Yapılan düzeltme | Son durum |
|---|---|---|
| Başarı notu yalnızca vize ve finalden hesaplanıyordu. | Ders başına "Bileşenler ve bonus" ekranı: ara sınav ve yarıyıl sonu gruplarına proje, ödev, kısa sınav gibi bileşenler eklenir. Örnek: ara sınav grubu = sınav %70 + proje %20 + kısa sınav %10, grup başarı notuna %40 katkı yapar. | Tamamlandı |
| Ağırlıklar doğrulanmıyordu. | Her grubun içindeki ağırlık toplamı %100 değilse kaydedilmez ve dönem sonu notu hesaplanmaz (ekranda düzeltme bağlantısı çıkar). | Tamamlandı |
| Bonus yoktu. | Bonus, başarı notuna en son ayrı bir ek puan olarak eklenir; dekanlığın belirlediği üst sınırı aşamaz, not 100'ü geçemez. Dönem sonu tablosunda bileşen ve bonus sütunları ile hesap formülü gösterilir. | Tamamlandı |

## 8. İşlem kayıtları

| Tespit edilen eksiklik | Yapılan düzeltme | Son durum |
|---|---|---|
| Kayıtlarda ders ve eski/yeni değer yoktu; kayıtlar görüntülenemiyordu. | Kayıtlara ders ve eski → yeni değer eklendi. "İşlem kayıtları" ekranı: tarih aralığı, kullanıcı, işlem türü ve ders filtresi; Excel indirme. | Tamamlandı |
| Kim kimin kaydını görür belirsizdi. | Dekanlık fakültenin, Bölüm Başkanlığı bölümün kullanıcı ve derslerinin, öğretim elemanı kendisinin ve yardımcılarının kayıtlarını görür. Yardımcının işlemleri kendi kimliğiyle kaydedilir. | Tamamlandı |
| Giriş denemeleri ve bileşen/bonus puanı değişikliklerinin ayrıntısı kaydedilmiyordu. | Başarılı/başarısız giriş, hesap kilitlenmesi ve süresi dolmuş geçici şifre IP ile kaydedilir. Bileşen puanı ve bonus değişiklikleri öğrenci numarası ve alan bazında eski → yeni değerle kaydedilir. | Tamamlandı |

## 9. Çok kitapçıklı sınavlar

| Tespit edilen eksiklik | Yapılan düzeltme | Son durum |
|---|---|---|
| Kitapçıklar arasında yalnızca soru sırası farkı destekleniyordu; şık sırası farkı yoktu. | Her kitapçık için "Şık sırası farklı olan sorular" alanı (ör. `3:BACDE`). Puanlama kitapçığın kendi anahtarıyla yapılır; öğrencinin işaretlediği şık A kitapçığının harfine çevrilerek saklanır, böylece şık (çeldirici) analizi bütün kitapçıklarda aynı şıkları sayar. | Tamamlandı |
| Eşleme yalnızca elle yapılabiliyordu. | Kitapçık belgeleri yüklüyse yapay zekâ soru ve şık eşlemesini önerir, B/C/D anahtarı A anahtarından türetilir. Eşleme tablosu öneriyi gösterir ve tutarsızlıkları işaretler; son onay öğretim elemanınındır. | Tamamlandı |
| — | Analiz tek (A) numaralandırmayla yapılır; aynı soru her kitapçıkta bir kez sayılır. | Tamamlandı |

## 10. Sınavın genel değerlendirmesi

| Tespit edilen eksiklik | Yapılan düzeltme | Son durum |
|---|---|---|
| Sınavın tamamı için yorum yazılamıyordu. | Analiz sayfasında "Sınav raporu" bölümü: genel başarı, zorlanılan konular, başarılı ve eksik öğrenme çıktıları, iyileştirme önerileri. Yapay zekâ ya da kural tabanlı (yapay zekâsız) taslak üretilebilir; öğretim elemanı düzenler ya da kendisi yazar. Yapay zekâ destekli metin raporda belirtilir. | Tamamlandı |

## 11. Raporun bölüm başkanlığına gönderilmesi

| Tespit edilen eksiklik | Yapılan düzeltme | Son durum |
|---|---|---|
| Bölüm başkanı raporları öğretim elemanı hazır demeden görüyordu. | Rapor durumu: **Taslak → Gönderildi → İncelendi / Revizyon istendi**. Taslak raporu yalnızca dersin öğretim elemanları görür. "Bölüm Başkanlığına Gönder" için sınavın tamamlanmış ve genel değerlendirmenin yazılmış olması gerekir; gönderen geri çekebilir. | Tamamlandı |
| Bölüm başkanının inceleme ekranı yoktu. | "Gelen raporlar" ekranı (durum filtresiyle). Bölüm başkanı "İncelendi" ya da notuyla "Revizyon iste" der; not öğretim elemanının ekranında görünür. Bütün adımlar işlem kaydına yazılır. | Tamamlandı |
| Gönderilmiş raporun sınavı (puan, anahtar, eşleştirme) hâlâ değiştirilebiliyordu; başkanın incelediği rapor sessizce değişebilirdi. | Gönderilmiş ya da incelenmiş raporun sınavı değiştirilemez ve silinemez; öğretim elemanı önce raporu "Geri çek"er, düzeltip yeniden gönderir. Geri çekme işlem kaydına yazılır. | Tamamlandı |

## 12. Bilgi İşlem rolü

| Tespit edilen eksiklik | Yapılan düzeltme | Son durum |
|---|---|---|
| Teknik yönetici akademik verilere de erişebiliyordu. | Bilgi İşlem Yöneticisi: dekanlık hesapları, yönetici şifre sıfırlama, fakülteler, yapay zekâ anahtarı. Ders, not, analiz ve rapor ekranlarına erişimi yoktur. | Tamamlandı |

## Teslim

| Tespit edilen eksiklik | Yapılan düzeltme | Son durum |
|---|---|---|
| Demo verisi her ortamda oluşuyordu. | Demo verisi yalnızca yerel geliştirme ortamında (`Tohum:DemoVeri`). Canlı kurulum yalnızca fakülte/bölüm yapısı, optik ana şablon ve üç ilk hesapla açılır; dönem, ders, öğrenci yoktur. | Tamamlandı |
| Şifreler ayar dosyasındaydı. | Bütün şifre ve anahtarlar user-secrets / ortam değişkeni / şifreli veritabanı alanında; depoda yoktur. | Tamamlandı |
| README eksikti. | Kurulum, teknolojiler, yapılandırma, entegrasyonlar, canlıya alma ve şifre kuralları README'ye yazıldı. | Tamamlandı |
| Rol kılavuzları yoktu. | Dekanlık, Bölüm Başkanlığı, Öğretim Elemanı, Yardımcı Öğretim Elemanı ve Bilgi İşlem için ekran görüntülü, adım adım kılavuzlar (PDF, `docs/kilavuz`): butonların görevleri, işlem sırası, dikkat edilecekler ve olası hata mesajlarıyla çözümleri. | Tamamlandı |
| Canlı adres yoktu. | MonsterASP.NET üzerinde HTTPS ile yayında: <https://selcuk-sds.runasp.net>. Canlı veritabanında demo verisi yoktur. | Tamamlandı |

## Tamamlanamayan / sınırlı kalan işlevler

| İşlev | Durum ve gerekçe |
|---|---|
| Yapay zekâ önerilerinin doğruluğu | Gemini'nin ücretsiz kotasıyla çalışır; kota dolduğunda ya da belge taranmış (resim) bir PDF olduğunda öneri üretilemeyebilir. Bu durumda bütün işlemler elle yapılır. |
| Word belgelerinde otomatik numaralandırma | Word'ün otomatik soru/şık numaraları metne geçmez; yapay zekâya sırayla saymasını söylüyoruz. Eşleme önerisi bu yüzden PDF belgelerde daha güvenilirdir. |
| Kurumsal kimlik doğrulama (LDAP/SSO) | Üniversite servisine erişimimiz olmadığı için sistem kendi hesaplarını yönetir (geçici şifre, ilk girişte zorunlu değişim, tahmin edilemezlik kontrolü). |
| Bologna'nın yeni sitesi | `bolognayeni.selcuk.edu.tr` adresinin güvenlik sertifikasının süresi dolmuş durumda (14.12.2026). Sistem sertifika denetimini atlamaz; eski siteye, o da yoksa kayıtlı kopyaya düşer. Eski sitede bulunmayan dersler için öğrenme çıktıları ders sayfasından elle eklenebilir. |
