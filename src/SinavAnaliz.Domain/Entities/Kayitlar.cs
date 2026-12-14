using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Domain.Entities;

/// <summary>
/// Şifremi unuttum talebi. Bölüm başkanı onaylar; kullanıcı talep koduyla gelip yeni şifresini kendisi belirler.
/// </summary>
public class SifreSifirlamaTalebi
{
    public int Id { get; set; }

    public int KullaniciId { get; set; }
    public Kullanici Kullanici { get; set; } = null!;

    /// <summary>Kullanıcıya gösterilen kısa kod. Veritabanında özeti (hash) saklanır.</summary>
    public string TalepKoduOzeti { get; set; } = "";

    public DateTime TalepTarihi { get; set; } = DateTime.Now;
    public OnayDurumu Durum { get; set; } = OnayDurumu.Beklemede;

    public int? OnaylayanId { get; set; }
    public Kullanici? Onaylayan { get; set; }
    public DateTime? KararTarihi { get; set; }

    /// <summary>Onaylı talep yalnızca bir kez kullanılabilir.</summary>
    public DateTime? KullanimTarihi { get; set; }
}

/// <summary>Bir sınav için üretilen analiz raporu (geçmiş yıllar için saklanır).</summary>
public class AnalizRaporu
{
    public int Id { get; set; }

    public int SinavId { get; set; }
    public Sinav Sinav { get; set; } = null!;

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    /// <summary>Yapay zekâ (veya kural tabanlı) tarafından üretilen değerlendirme ve öneriler.</summary>
    public string? Yorum { get; set; }
    public YapayZekaSaglayici Saglayici { get; set; }
    public string? Model { get; set; }

    /// <summary>Öğretim elemanının rapora eklediği düzenleme/açıklama notu (Yönerge 5/6).</summary>
    public string? OgretimElemaniNotu { get; set; }
}

/// <summary>OBİS'e aktarım anının kaydı. Sonradan sistemde yapılan değişiklik OBİS'i etkilemez.</summary>
public class ObisAktarimi
{
    public int Id { get; set; }

    public int DersAcilisId { get; set; }
    public DersAcilis DersAcilis { get; set; } = null!;

    public int KullaniciId { get; set; }
    public Kullanici Kullanici { get; set; } = null!;

    public DateTime Tarih { get; set; } = DateTime.Now;
    public string DosyaAdi { get; set; } = "";

    /// <summary>Aktarılan notların JSON anlık görüntüsü (numara, puan, harf).</summary>
    public string NotlarJson { get; set; } = "[]";
}

/// <summary>Kritik işlemlerin denetim kaydı.</summary>
public class IslemKaydi
{
    public long Id { get; set; }
    public int? KullaniciId { get; set; }
    public DateTime Tarih { get; set; } = DateTime.Now;
    public string Islem { get; set; } = "";
    public string? Detay { get; set; }

    /// <summary>İlgili ders açılışı (varsa): bölüm başkanı ve öğretim elemanı kayıtları buna göre süzülür.</summary>
    public int? DersAcilisId { get; set; }

    /// <summary>Değişiklik öncesi ve sonrası değer (gerektiğinde).</summary>
    public string? EskiDeger { get; set; }
    public string? YeniDeger { get; set; }
}

/// <summary>
/// Sonradan değiştirilen bir sınav notunun izi (Yönerge 3: eski/yeni değer, kullanıcı, tarih, gerekçe).
/// Elle puan düzeltmesi ve tamamlanmış açık uçlu sınavda puan değişikliği burada saklanır.
/// </summary>
public class NotDegisikligi
{
    public long Id { get; set; }

    public int SinavId { get; set; }
    public Sinav Sinav { get; set; } = null!;

    public int OgrenciId { get; set; }
    public Ogrenci Ogrenci { get; set; } = null!;

    public int KullaniciId { get; set; }
    public Kullanici Kullanici { get; set; } = null!;

    public DateTime Tarih { get; set; } = DateTime.Now;

    /// <summary>Değişiklikten önceki geçerli puan; null = sınava girmedi / puanı yoktu.</summary>
    public decimal? EskiPuan { get; set; }
    public decimal? YeniPuan { get; set; }

    /// <summary>Neyin değiştiği, ör. "S2: 4 → 6" veya "Elle düzeltme".</summary>
    public string? Ayrinti { get; set; }

    public string Gerekce { get; set; } = "";
}
