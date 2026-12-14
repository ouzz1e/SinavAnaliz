using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Domain.Entities;

/// <summary>
/// Optik okuyucu .txt dosyasının sabit genişlikli satır düzeni. Konumlar 0 tabanlıdır.
/// Değişiklik önerilir, dekan onaylayınca yürürlüğe girer.
/// </summary>
public class OptikFormSablonu
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public string? Aciklama { get; set; }

    public int NumaraBaslangic { get; set; } = 0;
    public int NumaraUzunluk { get; set; } = 9;

    // Varsayılanlar, hocanın verdiği gerçek optik okuyucu çıktısına göredir (docs/ornek-dosyalar/hoca_optik_ornegi.txt):
    // [0-8] numara · [9-17] boş · [18] sınav türü · [19] boş · [20] kitapçık · [21-40] ad soyad · [41] boş · [42-141] 100 cevap
    public int SinavTuruBaslangic { get; set; } = 18;
    public int SinavTuruUzunluk { get; set; } = 1;

    public int AdSoyadBaslangic { get; set; } = 21;
    public int AdSoyadUzunluk { get; set; } = 20;

    public int KitapcikBaslangic { get; set; } = 20;
    public int KitapcikUzunluk { get; set; } = 1;

    public int CevapBaslangic { get; set; } = 42;
    public int CevapUzunluk { get; set; } = 100;

    /// <summary>Hocanın kendi doldurduğu cevap anahtarı formu bu numarayla tanınır.</summary>
    public string CevapAnahtariNumarasi { get; set; } = "000000000";

    public OnayDurumu OnayDurumu { get; set; } = OnayDurumu.Beklemede;

    /// <summary>Onaylı şablonlar içinde yürürlükte olan (yalnızca bir tane).</summary>
    public bool Yururlukte { get; set; }

    public int OnerenId { get; set; }
    public Kullanici Oneren { get; set; } = null!;
    public DateTime OneriTarihi { get; set; } = DateTime.Now;

    public int? OnaylayanId { get; set; }
    public Kullanici? Onaylayan { get; set; }
    public DateTime? OnayTarihi { get; set; }
    public string? RedGerekcesi { get; set; }
}

/// <summary>Dönem sonu not hesabı ayarları (Yönerge Madde 7).</summary>
public class NotlandirmaAyari
{
    public int Id { get; set; }

    /// <summary>Yarıyıl içi (vize) katkı yüzdesi. Varsayılan %40.</summary>
    public int VizeYuzdesi { get; set; } = 40;

    /// <summary>Final/bütünleme katkı yüzdesi. Varsayılan %60.</summary>
    public int FinalYuzdesi { get; set; } = 60;

    /// <summary>Bir öğrenme çıktısının "sağlandı" sayılması için gereken başarı yüzdesi (CC alt sınırı: 60).</summary>
    public int CiktiBasariEsigi { get; set; } = 60;

    /// <summary>Bir öğrenciye verilebilecek en yüksek bonus puanı (başarı notuna eklenir; not 100'ü geçemez).</summary>
    public int EnFazlaBonus { get; set; } = 10;

    public DateTime? GuncellemeTarihi { get; set; }
    public int? GuncelleyenId { get; set; }
}

/// <summary>Harf notu aralığı (Yönerge Tablo 1).</summary>
public class HarfNotuAraligi
{
    public int Id { get; set; }
    public string Harf { get; set; } = "";
    public int AltSinir { get; set; }
    public int UstSinir { get; set; }
    public decimal Katsayi { get; set; }
    public string Aciklama { get; set; } = "";
}

public class YapayZekaAyari
{
    public int Id { get; set; }
    public YapayZekaSaglayici Saglayici { get; set; } = YapayZekaSaglayici.Yok;

    /// <summary>OpenAI uyumlu sağlayıcılar için temel adres. Örn: https://api.openai.com/v1</summary>
    public string? TemelAdres { get; set; }
    public string? Model { get; set; }

    /// <summary>ASP.NET Data Protection ile şifrelenmiş API anahtarı. Düz metin saklanmaz.</summary>
    public string? SifreliApiAnahtari { get; set; }

    public DateTime? GuncellemeTarihi { get; set; }
}
