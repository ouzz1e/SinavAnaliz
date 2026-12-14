# 03 — Veritabanı Tasarımı

Veritabanı **EF Core Code-First** ile kodda tanımlanır (`src/SinavAnaliz.Data/AppDbContext.cs`),
`Migrations` klasöründeki dosyalarla SQL Server'a uygulanır. İlişkileri kendimiz kurduk; hazır servis yok.

## ER diyagramı

```mermaid
erDiagram
    Fakulte ||--o{ Bolum : "içerir"
    Bolum ||--o{ Ders : "açar"
    Bolum ||--o{ Kullanici : "çalışır"
    Ders ||--o{ DersAcilis : "her dönem açılır"
    Donem ||--o{ DersAcilis : ""
    DersAcilis ||--o{ DersEgitmen : ""
    Kullanici ||--o{ DersEgitmen : "eğitmen"
    DersAcilis ||--o{ DersKaydi : "sınıf listesi"
    Ogrenci ||--o{ DersKaydi : ""
    DersAcilis ||--o{ OgrenmeCiktisi : "ÖÇ'ler"
    OgrenmeCiktisi |o--o{ OgrenmeCiktisi : "önceki dönemden kopya"
    DersAcilis ||--o{ Sinav : "vize/final/büt"
    OptikFormSablonu |o--o{ Sinav : "okuma formatı"
    Sinav ||--o{ Soru : ""
    Sinav ||--o{ CevapAnahtari : "kitapçık A/B"
    Soru ||--o{ SoruCiktiEslesme : ""
    OgrenmeCiktisi ||--o{ SoruCiktiEslesme : ""
    Sinav ||--o{ SinavSonucu : ""
    Ogrenci ||--o{ SinavSonucu : ""
    SinavSonucu ||--o{ SoruPuani : ""
    Soru ||--o{ SoruPuani : ""
    Sinav ||--o{ AnalizRaporu : ""
    DersAcilis ||--o{ ObisAktarimi : ""
    Kullanici ||--o{ SifreSifirlamaTalebi : ""
```

## Tablolar

| Tablo | Açıklama |
|---|---|
| `Fakulteler`, `Bolumler` | Kurum yapısı. Dekan fakülteyi, bölüm başkanı bölümü görür. |
| `Kullanicilar`, `Roller`, `KullaniciRolleri` | ASP.NET Identity (şifreler hash'li saklanır). |
| `Donemler` | Akademik yıl + yarıyıl. Biri "aktif"; diğerleri arşiv. |
| `Dersler` | Ders kataloğu (kod, ad). Dönemden bağımsız. |
| `DersAcilislari` | Dersin bir dönemde açılması. Dönemlik her şey buna bağlı. |
| `DersEgitmenleri` | Açılış ↔ öğretim elemanı (çoka-çok). **Yazma yetkisinin kaynağı.** |
| `Ogrenciler`, `DersKayitlari` | OBİS listesinden; kayıtta NÖ/İÖ bilgisi. |
| `OgrenmeCiktilari` | Dönemlik ÖÇ'ler; `KaynakCiktiId` ile yıllar arası izlenebilir. |
| `Sinavlar` | Tür, soru tipi, soru sayısı, kitapçık sayısı, sihirbaz durumu, kullanılan optik şablon. |
| `Sorular` | Soru no, metin (sınav dokümanından), max puan, iptal. |
| `CevapAnahtarlari` | Kitapçık başına doğru cevaplar, çoklu doğru, kitapçık soru sırası. |
| `SoruCiktiEslesmeleri` | Soru ↔ ÖÇ; kaynak (elle / yapay zekâ) ve gerekçe. |
| `SinavSonuclari` | Öğrencinin sınavı: kitapçık, ham optik cevaplar, girmedi, hesaplanan/düzeltilmiş puan. |
| `SoruPuanlari` | Öğrencinin her sorudan aldığı puan ve işaretlediği şık. **Tüm analizlerin ham verisi.** |
| `OptikFormSablonlari` | Optik `.txt` sütun düzeni + öneren/onaylayan (dekan). |
| `NotlandirmaAyarlari`, `HarfNotuAraliklari` | Yönerge Madde 7 ve Tablo 1 varsayılanları. |
| `YapayZekaAyarlari` | Sağlayıcı, adres, model, **şifreli** API anahtarı. |
| `SifreSifirlamaTalepleri` | Talep kodu **özeti** (kodun kendisi saklanmaz), onay durumu. |
| `AnalizRaporlari` | Üretilen yorum ve hocanın notu (geçmiş yıllar için saklanır). |
| `ObisAktarimlari` | OBİS'e aktarılan notların anlık görüntüsü. |
| `IslemKayitlari` | Denetim kaydı. |

## Silme kuralı

Yalnızca **sahiplik** ilişkilerinde zincirleme silme var (ör. sınav silinirse soruları, sonuçları,
cevap anahtarları da silinir). Öğrenci, kullanıcı, ders, dönem gibi kayıtlar başka kayıtlarda
kullanılıyorsa **silinemez** — notların yanlışlıkla kaybolmasını önler.
Kural tek yerde: `AppDbContext.SilmeKurallari()`.

## Migration komutları

```bash
dotnet ef migrations add <Ad> -p src/SinavAnaliz.Data -s src/SinavAnaliz.Web -o Migrations
```

```bash
dotnet ef database update -p src/SinavAnaliz.Data -s src/SinavAnaliz.Web
```

(Uygulama açılırken bekleyen migration'lar zaten otomatik uygulanır.)
