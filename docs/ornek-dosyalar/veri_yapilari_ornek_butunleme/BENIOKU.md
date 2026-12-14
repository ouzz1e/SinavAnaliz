# Veri Yapıları ve Uygulamaları — örnek bütünleme

Ders: **3301354 Veri Yapıları ve Uygulamaları** (demo veritabanı, hoca hesabı). Bütünleme sınavı iki şekilde
gösterilebilir; ikisi için de dosyalar bu klasörde. Öğrenciler gerçek değildir.

| Dosya | Ne için |
|---|---|
| `test_butunleme_optik.txt` | Çoktan seçmeli (test) bütünleme: optik okuyucu çıktısı, 25 soru, A/B kitapçığı, 14 öğrenci; eşleştirme adımını göstermek için hatalı kodlanmış kâğıtlar içerir (aşağıda) |
| `acik_uclu_butunleme_puanlar.xlsx` | Açık uçlu bütünleme: 5 soru × 20 puan, 14 öğrencinin puanları; girmeyen 18 öğrenci "X" |

Bütünlemeye, dönem sonunda FF veya DC alan öğrenciler girmiş gibi hazırlandı. İki dosyada da aynı 14 öğrenci var.
Optik dosya `../BMU201_butunleme_optik.txt` temel alınarak elle düzenlendi; üretici betik bu dosyayı yeniden üretmez.

> **Önemli:** Bu derste bir bütünleme sınavı zaten başlatılmış durumda (açık uçlu, 5 soru × 20 puan, puanı girilmemiş).
> Açık uçlu göstereceksen ondan devam et. Test olarak göstereceksen önce o sınavı sınav başlığındaki **"Sınavı sil"**
> ile sil, sonra dersten bütünlemeyi **çoktan seçmeli** olarak yeniden başlat. (Soruları girilmiş bir sınavın tipi
> değiştirilemez; "Çoktan seçmeliye çevir" düğmesi yalnızca hiç veri girilmemiş sınavda çıkar.)

---

## A) Açık uçlu bütünleme

| Adım | Ne yapılır | Ne görülmeli |
|---|---|---|
| 1. Sorular ve puanları | Sorular zaten girili: 5 soru, her biri 20 puan (toplam 100) | — |
| 2. Puan girişi | **Excel şablonu** yanındaki dosya kutusundan `acik_uclu_butunleme_puanlar.xlsx` seçilir → **Yükle** → **Puanları kaydet** | 14 öğrencinin puanı dolar, 18 öğrenci "girmedi" |
| 3. Öğrenme çıktıları | Hızlı giriş: ÖÇ1: `1`, ÖÇ2: `1`, ÖÇ3: `2`, ÖÇ4: `3`, ÖÇ5: `4`, ÖÇ6: `3`, ÖÇ7: `5` → **Kaydet** | Sınav tamamlanır |

**Analizde görülecekler:** 3. soru belirgin şekilde zor (ortalama %36), diğerleri %63–78. 3. soru ÖÇ4 ve ÖÇ6'yı
ölçtüğü için bu iki çıktı %60 eşiğinin altında kalır ve "bulgular" kısmında yazılır. En yüksek puan 79, en düşük 38.

Gösterirken anlatılabilecek: "Açık uçlu sınavda optik yok; hoca kâğıtları okurken puanları sistemden indirdiği
Excel şablonuna yazıp tek seferde yüklüyor. Bir sorunun puanı 20'yi aşarsa Excel daha girerken uyarıyor."

## B) Çoktan seçmeli (test) bütünleme

Optik dosyada, gerçek sınavlarda sık görülen kodlama hataları bilerek bırakıldı:

| Optikteki satır | Ne olmuş | Sistem ne yapar |
|---|---|---|
| `221108010` HÜSEYİN ÇETİN | Numaranın bir hanesi yanlış kodlanmış (3 → 8) | **Öneri:** 221103010 Hüseyin Çetin ("numara tek hane farklı, ad benzer") |
| `221130021` TUĞBA POLAT | Numaranın komşu iki hanesi yer değiştirmiş (03 → 30) | **Öneri:** 221103021 Tuğba Polat |
| `2211035 3` İSMAİL KARACA | Okuyucu bir haneyi okuyamamış | 1. adımda uyarı; eşleştirmede **öneri:** 221103523 İsmail Karaca |
| `221103615` YUSUF OZDEMIR | Numara yanlış **ve** ad Türkçe karaktersiz yazılmış | **Öneri:** 221103015 Yusuf Özdemir (ad benzerliğinden) |
| `211301528` KAAN KURT | Numara tamamen yanlış, ad doğru | **Öneri:** 221103528 Kaan Kurt ("ad soyad aynı, numara farklı kodlanmış") |
| `221103014` DİLARA KOÇ | Kitapçık türü işaretlenmemiş | Numara tutar ama "kitapçık türü okunamadı": listeden **A** seçilir |
| `221103004` ÖMER KURT (2. kez) | Aynı kâğıt iki kez okutulmuş | 1. adımda uyarı; ikinci satır eşleşmez, yok sayılır |
| `221104077` CAN YILMAZ | Sınıf listesinde yok (başka şubenin kâğıdı karışmış) | Eşleşmez ("sınıf listesinde karşılığı bulunamadı"), yok sayılır |
| `221103011` DİLARA ŞİMŞEK | İki soruda çift işaret (`*`), iki soru boş | Kesin eşleşir; çift işaretli ve boş sorular doğru sayılmaz |

| Adım | Ne yapılır | Ne görülmeli |
|---|---|---|
| 1. Optik dosyası | `test_butunleme_optik.txt` seçilir → **Yükle ve devam et** | 16 öğrenci satırı, 2 cevap anahtarı satırı; **2 uyarı**: okunamayan numara (`2211035 3`) ve iki kez okutulan 221103004 |
| 2. Cevap anahtarı | A ve B anahtarları optikten **kendiliğinden** gelir. B kitapçığında eşleme boş gelir: **"Ters sıra"** düğmesine basılır (B, A'nın ters sırası) → **Kaydet ve devam et** | 25 soru, her biri 4 puan; eşleme tablosunda "doğru şıklar tutarlı" |
| 3. Eşleştirme | 9 kesin eşleşme. Kontrol listesinde 5 **öneri** önerilen öğrenci seçili gelir; gerekçeleri gösterilip olduğu gibi bırakılır. Dilara Koç satırında kitapçık **A** seçilir. Eşleşmeyen 2 satır (Ömer Kurt'un ikinci kâğıdı, Can Yılmaz) "**Yok say**" seçili kalır → **Eşleştir ve puanla** | 14 öğrenci eşleşir; 18 öğrenci "optikte yok" (bütünlemeye girmeyenler, normal) |
| 4. Puanlar | Göz atılır → **Puanları kaydet** | 14 öğrencinin puanı (40–80 arası); 18'i "Sınava girmedi" |
| 5. Öğrenme çıktıları | Hızlı giriş: ÖÇ1: `6-10`, ÖÇ2: `1-3`, ÖÇ3: `4-5`, ÖÇ4: `11-13`, ÖÇ5: `16-22`, ÖÇ6: `14-15`, ÖÇ7: `23-25` → **Kaydet ve sınavı tamamla** | Sınav "Tamamlandı" |

Gösterirken anlatılabilecek:
- "B kitapçığının soruları A'nın ters sırası. Sistem bunu tahmin etmiyor; ben 'Ters sıra' diyorum. Boş bırakırsam kaydetmiyor."
- "Numarasını yanlış kodlayan öğrenciyi sistem numara ve ad benzerliğinden buluyor ama kendisi birleştirmiyor; ben onaylıyorum.
  Sınıf listesinde olmayan ya da iki kez okutulan kâğıt hiçbir öğrenciye yazılmıyor."

## Ardından: dönem sonu

**Dönem sonu notları** ekranında bütünlemeye giren 14 öğrencide bütünleme notu finalin yerine geçer
("Bütünleme notu kullanıldı"); girmeyenler final notuyla kalır. Buradan OBİS not dosyası indirilebilir ve dönem
kesinleştirilebilir (kesinleştirince sınavlar kilitlenir; kilidi yalnızca bölüm başkanı gerekçeyle açar).
