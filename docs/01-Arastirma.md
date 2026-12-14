# 01 — Araştırma Notları

Bu doküman, toplantı notları, örnek proje sunumu (`SDS-sunum.pptx`) ve resmî kaynaklardan
çıkarılan bulguları özetler.

---

## 1. Yasal / kurumsal dayanak — en önemli bulgu

**Selçuk Üniversitesi Ön Lisans ve Lisans Programları Ölçme ve Değerlendirme Esasları Yönergesi**
(Senato: 26/10/2023, karar 2023-130)

| Madde | İçerik | Sisteme etkisi |
|---|---|---|
| 5(3) | Yazılı sınavda en az **5**, test sınavında en az **25** soru | Sınav oluştururken uyarı |
| 5(4) | Sorular **"Ders Öğrenim Çıktıları" ile ilişkili olmalı** | Soru–ÖÇ eşleştirmesi zorunlu adım |
| 5(5) | Yazılı sınavda bir soru **30 puanı aşamaz**; testte tüm sorular **eşit puanlı** | Doğrulama kuralı |
| **5(6)** | Öğretim elemanı; soruların ÖÇ ile ilişkisini, **her sorunun başarı ortalamasını**, dersin genel ortalamasını ve **sağlanamayan ÖÇ için yapacağı düzenlemeyi** bölüm başkanlığına teslim eder | **Sistemin üreteceği "Sınav Değerlendirme Raporu" tam olarak bu belgedir** |
| 6 | Her sınav 100 puan üzerinden | Varsayılan toplam puan 100 |
| 7(1) | `HBN = (YİEP × YİEKY) + (F/BSP × F/BSKY)` | Dönem sonu not formülü |
| 7(6) | Yarıyıllık programda yıl içi **%40**, final/bütünleme **%60** | Varsayılan ağırlıklar (ayarlanabilir) |
| 12 | Final/bütünlemeye girmeyen → **0 puan, FF** | "Girmedi" işareti → FF |
| 14 | Küsuratlı HBN **en yakın tam sayıya** yuvarlanır (0,50 yukarı) | `Math.Round(x, MidpointRounding.AwayFromZero)` |

**Tablo 1 – Mutlak Değerlendirme Sistemi (varsayılan harf notu tablosu)**

| HBN aralığı | Katsayı | Harf | Açıklama |
|---|---|---|---|
| 88–100 | 4.00 | AA | Mükemmel |
| 80–87 | 3.50 | BA | Çok İyi |
| 73–79 | 3.00 | BB | İyi |
| 66–72 | 2.50 | CB | Orta |
| 60–65 | 2.00 | CC | Yeterli |
| 50–59 | 1.50 | DC | Şartlı geçer |
| 0–49 | 0.00 | FF | Başarısız |
| — | 0.00 | F | Devamsız başarısız |

> Not: Bütünleme notu, finalin yerine geçer (aynı %60 ağırlık).

Kaynak: [Selçuk Üni. Ölçme ve Değerlendirme Esasları Yönergesi (2023)](https://selcuk.edu.tr/contents/main/icerik/2448/Ön%20Li̇sans%20Ve%20Li̇sans%20Programlari%20Ölçme%20Ve%20Değerlendi̇rme%20Esaslari%20Yönergesi̇_14.11.2023_638355676883242220.pdf),
[Ön Lisans ve Lisans Eğitim-Öğretim ve Sınav Yönetmeliği](https://selcuk.edu.tr/contents/032010/icerik/46156/S-U-Onlisans-ve-Lisans-Egitim-Ogretim-ve-Sinav-Yonetmeligi-27-02-2017_637968533386453251.pdf)

---

## 2. Öğrenme çıktıları (Bologna)

- Selçuk'ta ders öğrenim çıktıları Bologna ders bilgi paketinde tanımlanır; yazımda SMART yaklaşımı,
  Bloom taksonomisi ve TYYÇ 6. düzey esas alınır.
  ([Bologna Kılavuzu](https://www.selcuk.edu.tr/contents/102/icerik/42732/BOLOGNA%20KILAVUZU_637963281779942073.pdf),
  [Öğrenim Çıktıları Eğitim Sunumu](https://selcuk.edu.tr/contents/kalite_komisyonu/icerik/58915/Öğrenim%20Çıktıları%20Eğitim%20Sunumu_638714335605788843.pdf))
- Toplantı notu: ÖÇ'ler her yıl **aynı kalabilir, güncellenebilir veya yenileri eklenebilir** — seçim hocada.
  → Tasarım: ÖÇ'ler **dönemlik ders açılışına** bağlı; "önceki dönemden kopyala" + düzenle.

## 3. Ölçme analizi formülleri (standart yöntemler)

| Ölçüt | Formül | Yorum |
|---|---|---|
| Madde güçlüğü `p` | doğru sayısı / öğrenci sayısı (açık uçluda: ortalama puan / max puan) | 0–0,20 çok zor … 0,81–1 çok kolay |
| Ayırt edicilik `D` | üst %27 doğru oranı − alt %27 doğru oranı | ≥0,40 çok iyi; <0,20 gözden geçir; negatif → cevap anahtarını kontrol et |
| **ÖÇ başarı oranı** | Σ(ÖÇ'ye bağlı sorulardan alınan puan) / Σ(bu soruların max puanı) | Eşik varsayılan **%60** (Tablo 1'deki "CC – Yeterli" alt sınırı) |
| Kapsam | Her ÖÇ'yi ölçen soru sayısı | 0 soru → "ölçülmemiş ÖÇ" uyarısı |
| Çeldirici analizi | Yanlış cevaplarda şık dağılımı | Bir yanlış şık aşırı seçiliyorsa soru/anahtar hatası şüphesi |

Kaynaklar: [MSKÜ Madde Analizi Kılavuzu](https://tip.mu.edu.tr/Newfiles/31/Content/6%20MSKÜ%20TIP%20FAKÜLTESİ%20SINAV%20MADDE%20ANALİZİ%20KILAVUZU.pdf),
[Muğla Sınav Kazanımı Akreditasyon Modülü](https://kalite.mu.edu.tr/Newfiles/130/Content/Sınav%20Kazanımı%20Akreditasyon%20Uyum%20ve%20Raporlama%20İşlemleri%20Modülü%20Kılavuz.pdf),
[Bozok Üni. ÖÇ raporu örneği](https://bozok.edu.tr/Dosya/181fd0ce-8.pdf)

## 4. Yapay zekâ ile Soru–ÖÇ eşleştirme

- Literatür ağırlıkla Bloom düzeyi sınıflandırmasına odaklı; LLM'ler sıfır-atışta ~%72 doğrulukla çalışıyor
  ([Kumar vd., 2025 – arXiv:2511.10903](https://arxiv.org/abs/2511.10903)).
- **Sonuç:** Yapay zekâ **öneri** üretir, **hoca onaylar/düzeltir** (insan onaylı akış). Model eğitilmez
  (toplantı notu), yalnızca API bağlanır.
- **KVKK:** API'ye **öğrenci adı/numarası gönderilmez**; yalnızca soru metinleri, ÖÇ metinleri ve
  toplu istatistikler gönderilir.
- Hocaların API'si henüz belli değil → **sağlayıcıdan bağımsız** katman:
  - `Anthropic` (Claude Messages API)
  - `OpenAI uyumlu` (OpenAI, Google Gemini'nin OpenAI uyumlu ucu, Groq, yerel Ollama …)
  - `Yok` → kural tabanlı analiz metni (sistem API olmadan da çalışır)

## 5. Örnek proje (SDS sunumu) — alınacaklar ve farklarımız

**Alınacaklar:** 5 adımlı sınav sihirbazı (Dosya → Cevap anahtarı → Eşleştirme → Not düzenleme → ÖÇ),
optik form ayarlarının koddan bağımsız tutulması, numara bozukluklarına toleranslı eşleştirme,
dönem değerlendirme ekranı, şifre sıfırlama talep/onay akışı, soru bazlı başarı halkaları.

**Farklarımız (toplantı notlarından):**
| Konu | Örnek proje | Bizim sistem |
|---|---|---|
| Roller | Admin / Admin+Öğr. Üyesi / Öğr. Üyesi | **Öğretim Elemanı (R/W)**, **Bölüm Başkanı (R)**, **Dekan (R)**, Sistem Yöneticisi |
| Şifre sıfırlama | Admin onaylar, şifre kurala göre üretilir | **Bölüm başkanı onaylar, yeni şifreyi kullanıcı kendisi belirler** |
| Optik format | Admin değiştirir | Değişiklik **dekanlık onayından** sonra yürürlüğe girer |
| Cevap anahtarı | Elle / optikten seç | Elle tıklama, **metin (ABCDBA…)**, **optikteki anahtar satırı otomatik** |
| Sınıf listesi | Tek dosya | **NÖ ve İÖ** iki ayrı OBİS Excel'i |
| ÖÇ eşleştirme | Elle işaretleme | **Yapay zekâ önerisi + hoca onayı** |
| Açık uçlu | Var | Sınav dokümanı + soru bazlı puan girişi (cevap kâğıdı yok) |
| Çıktı | Excel / yazdır | **Word raporu (Yönerge 5/6 formatında)** + OBİS için Excel |
| Mimari | Web API + React | **ASP.NET Core MVC** (hoca MVC'ye dikkat ediyor) |

## 6. Teknoloji kararları

| Bileşen | Seçim | Neden |
|---|---|---|
| Çatı | **ASP.NET Core MVC (.NET 10 LTS)** | Hoca MVC istiyor; Controller/Model/View ayrımı net |
| Veritabanı | **SQL Server Express** | Makinede kurulu; okul altyapısında yaygın; SSMS ile ER diyagramı gösterilebilir |
| ORM | EF Core 10 (Code-First + Migrations) | İlişkileri kodla tanımlayıp kendimiz kuruyoruz |
| Kimlik | ASP.NET Core Identity + roller | Hazır, güvenli parola saklama |
| Excel | ClosedXML (MIT) | OBİS listesi okuma, OBİS'e not çıktısı |
| Word | DocumentFormat.OpenXml (MIT) | Düzenlenebilir rapor (hoca imzalayıp teslim eder) |
| PDF okuma | PdfPig (Apache-2.0) | Sınav dokümanından soru metinleri |
| Grafik (rapor) | ScottPlot (MIT) | Word'e gömülecek PNG grafikler |
| Grafik (web) | Chart.js (MIT) | Etkileşimli grafikler |
| Arayüz | Bootstrap 5.3 + Bootstrap Icons | Derleme adımı yok, temiz ve tutarlı |
| Test | xUnit | Optik ayrıştırma, puanlama, analiz formülleri |

> **QuestPDF kullanılmadı:** Community lisansı (v3.0, Temmuz 2026) kamu kurumlarını kapsam dışı
> bırakıyor; devlet üniversitesi için risk. ([lisans](https://questpdf.com/license/community.html))
