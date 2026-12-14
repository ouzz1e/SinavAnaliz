# Örnek dosyalar

Geliştirme ve sunum içindir; **gerçek öğrenci verisi değildir**. `python tools/ornek_dosya_uret.py`
ile yeniden üretilir (aynı tohumla her seferinde aynı dosyalar çıkar).

| Dosya | İçerik |
|---|---|
| `hoca_optik_ornegi.txt` | **Hocanın verdiği gerçek optik okuyucu çıktısı** (15 öğrenci, A/B anahtarı). Sistemin varsayılan formatı bu dosyaya göre ayarlandı. |
| `hoca_sinif_listesi.xlsx` | **Hocanın verdiği OBİS sınıf listesi** (17 öğrenci): `OGRENCINO \| ADSOYAD \| SINAVNOTU`. OBİS'e not yükleme dosyası da aynı düzende. |
| `BMU201_vize_optik.txt` | Demo vize optik dosyası, gerçek okuyucuyla aynı format ve UTF-8. 25 soru. |
| `BMU201_sinif_listesi_NO.xlsx` | Demo normal öğretim listesi (22 öğrenci), hocanın listesiyle aynı düzende. |
| `BMU201_sinif_listesi_IO.xlsx` | İkinci öğretim listesi (10 öğrenci). |
| `BMU201_butunleme_optik.txt` | Bütünleme optik dosyası (sınav türü hanesi **3**), yeni cevap anahtarı, A/B kitapçığı, **14 öğrenci**. |

## Gerçek optik formatı (hocanın dosyasından çıkarıldı)

Satır başına 142 karakter, 0'dan sayarak:

| Konum | Alan |
|---|---|
| 0–8 | Öğrenci numarası (9 hane). Cevap anahtarında `000000000` |
| 9–17 | Boşluk |
| 18 | Sınav türü (öğrencide `1`; anahtar satırında boş) |
| 20 | Kitapçık (A/B) |
| 21–40 | Ad soyad (20 karakter) |
| 42–141 | Cevaplar (100 soruluk alan; sınav 25 soruysa gerisi boşluk) |

Dosya UTF-8'dir; son satırın sonundaki boşluklar kırpılmıştır. Okuyucu bazen bir haneyi okuyamaz
(`2133110 2` gibi): sistem bunu uyarır ve eşleştirmede doğru öğrenciyi önerir.

### Hocanın dosyalarıyla deneme (sunumda gösterilebilir)

1. Herhangi bir ders → Sınıf listesi → NÖ → `hoca_sinif_listesi.xlsx` → "17 öğrenci" yüklenir.
2. Vize → Çoktan seçmeli → `hoca_optik_ornegi.txt` → "15 öğrenci satırı, 2 cevap anahtarı satırı"; A ve B anahtarı otomatik gelir.
3. Eşleştirme: 13 birebir eşleşme; `2133110 2` → **213311042 AHMET MEHMET** ve `223301027` → **203301027 İSMAİL HAYTA**
   önerilir; `ALİ VELİ` ile `AYŞE FATMA` sınava girmemiştir.
4. Sonuçlar → **OBİS not dosyası**: `OGRENCINO | ADSOYAD | SINAVNOTU`, girmeyenlerde boş.

## Bilinçli olarak eklenen durumlar (demo dosyaları)

Sınav girişi adımlarında ve analizde sistemin bunları doğru ele aldığı görülebilsin diye:

- **İki cevap anahtarı satırı** (numara `000000000`): A ve B kitapçığı.
- **B kitapçığı**, A'daki soruların **ters sırası**dır: B'nin 1. sorusu = A'nın 25. sorusu.
- **Sınava girmeyen öğrenci:** `221103006` listede var, optik dosyada yok.
- **Numarasını yanlış kodlayan öğrenci:** `221103013`, optik formda bir hanesi farklı.
  Eşleştirme adımında elle düzeltilmesi gerekir.
- **Zor soru grubu:** 11–15. sorular belirgin şekilde düşük başarılı. Bu soruları ölçen öğrenme çıktısı
  analizde "yetersiz" çıkmalı.
- **Çeldirici:** 12. soruda yanlış yapanların çoğu aynı şıkkı işaretler.

## Bütünleme dosyası

Demo veritabanında dönem sonunda FF veya DC alan öğrenciler bütünlemeye girmiş gibi hazırlandı.
FF alanlardan ikisi (`221103006` Ece Arslan, `221103531` Ahmet Kaya) bütünlemeye de gelmedi, bu yüzden dosyada yoklar.
Bütünlemede öğrencilerin başarısı finale göre biraz daha yüksek (çalışıp gelmişler).

### Sunumda bütünleme girişi (3301354 Veri Yapıları ve Uygulamaları → Bütünleme → Çoktan seçmeli)

| Adım | Ne yapılır | Ne görülmeli |
|---|---|---|
| 1. Optik dosyası | `BMU201_butunleme_optik.txt` seçilir → **Yükle ve devam et** | "14 öğrenci satırı okundu, 2 cevap anahtarı satırı bulundu." |
| 2. Cevap anahtarı | A ve B anahtarları **optikten otomatik** gelir. B kitapçığında **"Ters sıra"** düğmesine basılır (B, A'nın ters sırası) → **Kaydet ve devam et** | Soru sayısı 25, her soru 4 puan |
| 3. Eşleştirme | Kontrol edilecek satır yoktur → **Eşleştir ve puanla** | 14 birebir eşleşme; **18 öğrenci "optikte yok"** — bütünlemeye girmeyenler, bu normaldir |
| 4. Puanlar | Göz atılır → **Puanları kaydet** | 14 öğrencinin puanı; 18'i "Sınava girmedi" |
| 5. Öğrenme çıktıları | Hızlı giriş kutularına (dersin 7 çıktısı Bologna'dan): ÖÇ1: `6-10`, ÖÇ2: `1-3`, ÖÇ3: `4-5`, ÖÇ4: `11-13`, ÖÇ5: `16-22`, ÖÇ6: `14-15`, ÖÇ7: `23-25` → **Kaydet ve sınavı tamamla** | Sınav "Tamamlandı" |

Ardından **Dönem sonu notları**: bütünlemeye girenlerde bütünleme notu finalin yerine geçer
("Bütünleme notu kullanıldı"), girmeyenler final notuyla kalır.

> "Ters sıra"ya basmayı unutursanız B kitapçıklı öğrencilerin puanı yanlış hesaplanır. Fark ederseniz 2. adıma dönüp
> düzeltin ve kaydedin; puanlar kendiliğinden yeniden hesaplanır.
