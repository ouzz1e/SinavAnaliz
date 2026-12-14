using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Web.ViewModels;

public class DersOgrenciSatiriVM
{
    public string Numara { get; set; } = "";
    public string AdSoyad { get; set; } = "";
    public OgretimTuru OgretimTuru { get; set; }
}

public class BolognaOnizlemeVM
{
    public int AcilisId { get; set; }
    public string DersKodu { get; set; } = "";
    public string DersAdi { get; set; } = "";
    public SinavAnaliz.Services.Bologna.BolognaDers? Ders { get; set; }
    public string? Hata { get; set; }
    public string? SayfaAdresi { get; set; }

    /// <summary>Derste zaten tanımlı çıktıların karşılaştırma anahtarları (aynı çıktı tekrar eklenmez).</summary>
    public HashSet<string> MevcutCiktilar { get; set; } = [];

    /// <summary>Aktarımdan sonraki çıktı listesi: Bologna sırası, eklenecekler ve sıra değişiklikleri.</summary>
    public List<SinavAnaliz.Services.Sinavlar.BolognaSiraSatiri> Plan { get; set; } = [];
}

public record EkipUyesiVM(int Id, string AdSoyad);

/// <summary>Ders sayfasındaki sınav dışı bileşen kartı (proje, ödev, kısa sınav).</summary>
public record BilesenKartiVM(string Ad, DegerlendirmeGrubu Grup, int Agirlik, int PuanGirilen);

public class DersDetayVM
{
    public int AcilisId { get; set; }
    public string Kod { get; set; } = "";
    public string Ad { get; set; } = "";
    public string DonemAdi { get; set; } = "";
    /// <summary>Sorumlu öğretim elemanları.</summary>
    public List<string> Egitmenler { get; set; } = [];
    public List<EkipUyesiVM> Yardimcilar { get; set; } = [];

    /// <summary>Kullanıcı dersin sorumlusu mu? Yalnızca sorumlu yardımcı atayıp kaldırabilir.</summary>
    public bool Sorumlu { get; set; }
    public List<EkipUyesiVM> YardimciAdaylari { get; set; } = [];

    /// <summary>Kullanıcı bu dersin eğitmeni mi? Değilse sayfa salt okunurdur.</summary>
    public bool Yazabilir { get; set; }

    /// <summary>Dönem sonu kesinleştirildiyse tarihi; ders herkes için salt okunurdur.</summary>
    public DateTime? KesinlesmeTarihi { get; set; }

    /// <summary>Geçmiş (arşiv) döneme ait: herkes için salt okunur.</summary>
    public bool Arsiv { get; set; }

    public List<DersOgrenciSatiriVM> Ogrenciler { get; set; } = [];
    public List<SinavKartiVM> Sinavlar { get; set; } = [];
    public List<CiktiSatiriVM> Ciktilar { get; set; } = [];
    public List<BilesenKartiVM> Bilesenler { get; set; } = [];
    /// <summary>Bonus puan verilen öğrenci sayısı.</summary>
    public int BonusAlan { get; set; }
    public SinavAnaliz.Services.Sinavlar.OncekiDonemCiktilari? OncekiDonemCiktilari { get; set; }
    public int NormalOgretimSayisi => Ogrenciler.Count(o => o.OgretimTuru == OgretimTuru.NormalOgretim);
    public int IkinciOgretimSayisi => Ogrenciler.Count(o => o.OgretimTuru == OgretimTuru.IkinciOgretim);
}
