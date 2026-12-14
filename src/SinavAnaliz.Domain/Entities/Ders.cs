using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Domain.Entities;

/// <summary>Ders kataloğu. Dönemden bağımsızdır; her dönem bir <see cref="DersAcilis"/> ile açılır.</summary>
public class Ders
{
    public int Id { get; set; }
    public string Kod { get; set; } = "";
    public string Ad { get; set; } = "";

    public int BolumId { get; set; }
    public Bolum Bolum { get; set; } = null!;

    // ---- Bologna ders planından gelen bilgiler (elle eklenen derste boş kalabilir) ----

    /// <summary>Dersin okutulduğu sınıf (1–4).</summary>
    public int? Sinif { get; set; }

    /// <summary>Dersin okutulduğu yarıyıl (güz/bahar).</summary>
    public Yariyil? Yariyil { get; set; }

    /// <summary>Zorunlu (true) ya da seçmeli (false).</summary>
    public bool? Zorunlu { get; set; }

    public int? Akts { get; set; }
    public string? Dil { get; set; }

    /// <summary>Bologna'daki ders koordinatörü (öğretim elemanı eşleştirmesinde öneri olarak kullanılır).</summary>
    public string? BolognaKoordinator { get; set; }

    /// <summary>Bilgilerin Bologna'dan son aktarıldığı an; null = elle eklendi.</summary>
    public DateTime? BolognaGuncellemeTarihi { get; set; }

    public ICollection<DersAcilis> Acilislar { get; set; } = [];
}

/// <summary>Bir dersin belirli bir dönemde açılması. Sınavlar, öğrenciler ve öğrenme çıktıları buna bağlıdır.</summary>
public class DersAcilis
{
    public int Id { get; set; }

    public int DersId { get; set; }
    public Ders Ders { get; set; } = null!;

    public int DonemId { get; set; }
    public Donem Donem { get; set; } = null!;

    /// <summary>
    /// Dönem sonu kesinleştirildiyse tarihi. Kesinleşen açılışta öğrenme çıktıları, eşleştirmeler, sınavlar ve puanlar
    /// değiştirilemez; böylece verilmiş raporlar sonradan sessizce değişmez. Kilidi bölüm başkanı açabilir.
    /// </summary>
    public DateTime? KesinlesmeTarihi { get; set; }

    /// <summary>
    /// Ders kesinleştirildiğinde ya da dönem kapatıldığında sabitlenen not kuralı (JSON: yüzdeler, eşik, bonus sınırı, harf
    /// aralıkları). Doluysa dönem sonu ve analiz bu kuralla hesaplanır; dekanlığın sonraki değişiklikleri bu dersi etkilemez.
    /// </summary>
    public string? NotKuraliAnligi { get; set; }

    /// <summary>Ara sınav (vize) sınavının ara sınav grubu içindeki ağırlığı (%); kalanı proje, ödev, kısa sınav gibi bileşenlerindir.</summary>
    public int VizeGrupIciAgirlik { get; set; } = 100;

    /// <summary>Final / bütünleme sınavının yarıyıl sonu grubu içindeki ağırlığı (%).</summary>
    public int FinalGrupIciAgirlik { get; set; } = 100;

    public ICollection<DersEgitmen> Egitmenler { get; set; } = [];
    public ICollection<DersKaydi> Kayitlar { get; set; } = [];
    public ICollection<OgrenmeCiktisi> OgrenmeCiktilari { get; set; } = [];
    public ICollection<Sinav> Sinavlar { get; set; } = [];
    public ICollection<ObisAktarimi> ObisAktarimlari { get; set; } = [];
    public ICollection<NotBileseni> NotBilesenleri { get; set; } = [];
}

/// <summary>
/// Sınav dışı not bileşeni (proje, ödev, kısa sınav…). Ait olduğu grubun (ara sınav / yarıyıl sonu) içinde ağırlığı
/// vardır; grup içi ağırlıkların toplamı sınavla birlikte %100 olmalıdır.
/// </summary>
public class NotBileseni
{
    public int Id { get; set; }
    public int DersAcilisId { get; set; }
    public DersAcilis DersAcilis { get; set; } = null!;

    public DegerlendirmeGrubu Grup { get; set; }
    public string Ad { get; set; } = "";

    /// <summary>Grup içindeki ağırlık (%).</summary>
    public int Agirlik { get; set; }

    public ICollection<BilesenPuani> Puanlar { get; set; } = [];
}

/// <summary>Öğrencinin bir bileşenden aldığı puan (0–100). Girilmeyen puan 0 sayılır.</summary>
public class BilesenPuani
{
    public int NotBileseniId { get; set; }
    public NotBileseni NotBileseni { get; set; } = null!;
    public int OgrenciId { get; set; }
    public Ogrenci Ogrenci { get; set; } = null!;
    public decimal Puan { get; set; }
}

/// <summary>Başarı notuna ayrıca eklenen bonus puanı; dekanlığın belirlediği sınırı aşamaz, not 100'ü geçemez.</summary>
public class BonusPuani
{
    public int DersAcilisId { get; set; }
    public DersAcilis DersAcilis { get; set; } = null!;
    public int OgrenciId { get; set; }
    public Ogrenci Ogrenci { get; set; } = null!;
    public decimal Puan { get; set; }
    public string? Aciklama { get; set; }
}

/// <summary>Ders açılışı ↔ öğretim elemanı (çoka-çok).</summary>
public class DersEgitmen
{
    public int DersAcilisId { get; set; }
    public DersAcilis DersAcilis { get; set; } = null!;

    public int KullaniciId { get; set; }
    public Kullanici Kullanici { get; set; } = null!;

    /// <summary>
    /// Yardımcı öğretim elemanı (Yönerge 2): sorumlu öğretim elemanıyla aynı sınav/puanlama/rapor işlemlerini yapar,
    /// ama başka yardımcı atayamaz. Sorumlu eğitmenler yönetim panelinden, yardımcılar dersin sorumlusu tarafından atanır.
    /// </summary>
    public bool Yardimci { get; set; }
}

public class Ogrenci
{
    public int Id { get; set; }

    /// <summary>9 haneli öğrenci numarası.</summary>
    public string Numara { get; set; } = "";
    public string AdSoyad { get; set; } = "";

    public ICollection<DersKaydi> Kayitlar { get; set; } = [];
}

/// <summary>Öğrencinin bir ders açılışına kaydı (OBİS sınıf listesinden gelir).</summary>
public class DersKaydi
{
    public int Id { get; set; }

    public int DersAcilisId { get; set; }
    public DersAcilis DersAcilis { get; set; } = null!;

    public int OgrenciId { get; set; }
    public Ogrenci Ogrenci { get; set; } = null!;

    public OgretimTuru OgretimTuru { get; set; }
}

/// <summary>
/// Ders öğrenme çıktısı. Dönemlik ders açılışına bağlıdır; böylece her yıl aynen kopyalanabilir,
/// düzenlenebilir veya yenisi eklenebilir ve geçmiş yılların analizleri bozulmaz.
/// </summary>
public class OgrenmeCiktisi
{
    public int Id { get; set; }

    public int DersAcilisId { get; set; }
    public DersAcilis DersAcilis { get; set; } = null!;

    public int SiraNo { get; set; }
    public string Aciklama { get; set; } = "";

    /// <summary>Önceki dönemden kopyalandıysa kaynak çıktı (yıllar arası karşılaştırma için).</summary>
    public int? KaynakCiktiId { get; set; }
    public OgrenmeCiktisi? KaynakCikti { get; set; }

    /// <summary>
    /// Kullanımdan kaldırıldıysa tarihi. Kaldırılan çıktı silinmez: kullanıldığı sınavlardaki eşleşmeler ve analizler
    /// aynen kalır; yeni eşleştirmede, sıralamada ve sonraki döneme kopyada yer almaz. Geri alınabilir.
    /// </summary>
    public DateTime? KaldirilmaTarihi { get; set; }

    public ICollection<SoruCiktiEslesme> Eslesmeler { get; set; } = [];

    public string Kod => $"ÖÇ{SiraNo}";
}
