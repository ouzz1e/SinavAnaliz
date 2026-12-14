using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Domain.Entities;

public class Sinav
{
    public int Id { get; set; }

    public int DersAcilisId { get; set; }
    public DersAcilis DersAcilis { get; set; } = null!;

    public SinavTuru Tur { get; set; }
    public SoruTipi SoruTipi { get; set; }
    public DateOnly? Tarih { get; set; }

    public int SoruSayisi { get; set; }
    public int KitapcikSayisi { get; set; } = 1;
    public decimal ToplamPuan { get; set; } = 100;

    public SinavDurumu Durum { get; set; } = SinavDurumu.Taslak;

    /// <summary>Sınavı yapan optik form şablonu (format sonradan değişse de eski sınav okunabilir).</summary>
    public int? OptikFormSablonuId { get; set; }
    public OptikFormSablonu? OptikFormSablonu { get; set; }

    /// <summary>Yüklenen sınav dokümanı (soru kağıdı) — dosya adı ve çıkarılan düz metin.</summary>
    public string? DokumanDosyaAdi { get; set; }
    public string? DokumanMetni { get; set; }

    /// <summary>Yüklenen ham optik dosyası içeriği (yeniden işlemek için saklanır).</summary>
    public string? OptikDosyaIcerigi { get; set; }

    // ---- Analiz raporu ve bölüm başkanlığına gönderim ----

    public RaporDurumu RaporDurumu { get; set; } = RaporDurumu.Taslak;
    public DateTime? RaporGonderimTarihi { get; set; }
    public int? RaporGonderenId { get; set; }
    public Kullanici? RaporGonderen { get; set; }

    /// <summary>Bölüm başkanının revizyon isteği ya da inceleme notu.</summary>
    public string? RaporBaskanNotu { get; set; }
    public DateTime? RaporKararTarihi { get; set; }

    /// <summary>
    /// Sınavın genel değerlendirmesi (genel başarı, zorlanılan konular, sağlanan/eksik çıktılar, öneriler). Yapay zekâ
    /// taslak üretebilir; son metin her zaman öğretim elemanınındır.
    /// </summary>
    public string? GenelDegerlendirme { get; set; }

    /// <summary>Genel değerlendirmenin ilk taslağı yapay zekâyla mı üretildi (raporda belirtilir).</summary>
    public bool GenelDegerlendirmeYapayZeka { get; set; }

    /// <summary>Cevap anahtarının nereden geldiği (yapay zekâ önerisi, optik anahtar satırı, elle giriş; düzeltildiyse belirtilir).</summary>
    public string? AnahtarKaynagi { get; set; }

    /// <summary>Cevap anahtarını kontrol edip onaylayan öğretim elemanı ve zamanı; onaysız değerlendirme başlamaz.</summary>
    public int? AnahtarOnaylayanId { get; set; }
    public Kullanici? AnahtarOnaylayan { get; set; }
    public DateTime? AnahtarOnayTarihi { get; set; }

    public int OlusturanId { get; set; }
    public Kullanici Olusturan { get; set; } = null!;
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    public DateTime? GuncellemeTarihi { get; set; }

    public ICollection<Soru> Sorular { get; set; } = [];
    public ICollection<CevapAnahtari> CevapAnahtarlari { get; set; } = [];
    public ICollection<SoruKitapcigi> SoruKitapciklari { get; set; } = [];
    public ICollection<SinavSonucu> Sonuclar { get; set; } = [];
    public ICollection<AnalizRaporu> Raporlar { get; set; } = [];
}

/// <summary>Sınavdaki bir soru. Numara, A kitapçığındaki sırayı esas alır.</summary>
public class Soru
{
    public int Id { get; set; }

    public int SinavId { get; set; }
    public Sinav Sinav { get; set; } = null!;

    public int No { get; set; }
    public string? Metin { get; set; }
    public decimal MaxPuan { get; set; }

    /// <summary>İptal edilen soru herkese tam puan sayılır ve analizden çıkarılır.</summary>
    public bool Iptal { get; set; }

    public ICollection<SoruCiktiEslesme> Eslesmeler { get; set; } = [];
}

/// <summary>Bir kitapçığın cevap anahtarı.</summary>
public class CevapAnahtari
{
    public int Id { get; set; }

    public int SinavId { get; set; }
    public Sinav Sinav { get; set; } = null!;

    /// <summary>A, B, ...</summary>
    public string Kitapcik { get; set; } = "A";

    /// <summary>Doğru cevaplar, her soru bir karakter: "ABCDBA...". Birden fazla doğru şık için "[AB]" kullanılmaz;
    /// bunun yerine <see cref="CokluDogrular"/> alanı kullanılır.</summary>
    public string Cevaplar { get; set; } = "";

    /// <summary>Birden fazla şıkkı doğru kabul edilen sorular. Örn: "7:AB;12:CD".</summary>
    public string? CokluDogrular { get; set; }

    /// <summary>Bu kitapçıktaki i. sorunun A kitapçığındaki karşılığı, virgülle: "3,1,2,...". Boşsa sıra aynıdır.</summary>
    public string? SoruSiralamasi { get; set; }

    /// <summary>
    /// Şık sırası farklı olan sorular, bu kitapçığın soru numarasıyla: "3:BACDE; 7:CABED". Değer, bu kitapçıktaki A, B, C…
    /// şıklarının A kitapçığındaki harfidir (3:BACDE → bu kitapçığın A şıkkı A kitapçığında B şıkkıdır). Boş = aynı şık sırası.
    /// </summary>
    public string? SikSiralamasi { get; set; }
}

/// <summary>Öğretim elemanının yüklediği soru kitapçığı belgesi (PDF ya da Word), kitapçık başına bir tane.</summary>
public class SoruKitapcigi
{
    public int Id { get; set; }
    public int SinavId { get; set; }
    public Sinav Sinav { get; set; } = null!;
    public string Kitapcik { get; set; } = "A";
    public string DosyaAdi { get; set; } = "";
    public string IcerikTuru { get; set; } = "";
    public byte[] Icerik { get; set; } = [];
    /// <summary>Belgeden çıkarılan düz metin (Word belgeleri yapay zekâya bu metinle gönderilir).</summary>
    public string? Metin { get; set; }
    public DateTime YuklemeTarihi { get; set; } = DateTime.Now;
    public int YukleyenId { get; set; }
}

public class SoruCiktiEslesme
{
    public int SoruId { get; set; }
    public Soru Soru { get; set; } = null!;

    public int OgrenmeCiktisiId { get; set; }
    public OgrenmeCiktisi OgrenmeCiktisi { get; set; } = null!;

    public EslesmeKaynagi Kaynak { get; set; }

    /// <summary>Yapay zekânın eşleştirme gerekçesi (hocanın kontrolü için).</summary>
    public string? Gerekce { get; set; }
}

/// <summary>Bir öğrencinin bir sınavdaki sonucu.</summary>
public class SinavSonucu
{
    public int Id { get; set; }

    public int SinavId { get; set; }
    public Sinav Sinav { get; set; } = null!;

    public int OgrenciId { get; set; }
    public Ogrenci Ogrenci { get; set; } = null!;

    public string? Kitapcik { get; set; }

    /// <summary>Eşleştirildiği optik dosyası satırı (eşleştirme ekranı tekrar açıldığında seçimi korumak için).</summary>
    public int? OptikSatirNo { get; set; }

    /// <summary>Optikten okunan ham cevap dizisi (çoktan seçmeli).</summary>
    public string? OptikCevaplar { get; set; }

    /// <summary>Sınava girmedi → puan 0, final/bütünlemede harf notu FF.</summary>
    public bool Girmedi { get; set; }

    /// <summary>Sorulardan hesaplanan puan.</summary>
    public decimal HesaplananPuan { get; set; }

    /// <summary>Hocanın elle düzelttiği puan (itiraz vb.). Doluysa bu esas alınır.</summary>
    public decimal? DuzeltilmisPuan { get; set; }

    public decimal Puan => Girmedi ? 0 : DuzeltilmisPuan ?? HesaplananPuan;

    public ICollection<SoruPuani> SoruPuanlari { get; set; } = [];
}

public class SoruPuani
{
    public int SinavSonucuId { get; set; }
    public SinavSonucu SinavSonucu { get; set; } = null!;

    public int SoruId { get; set; }
    public Soru Soru { get; set; } = null!;

    public decimal Puan { get; set; }

    /// <summary>Çoktan seçmelide öğrencinin işaretlediği şık (boş = ' ').</summary>
    public string? Cevap { get; set; }
}
