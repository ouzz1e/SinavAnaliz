using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Web.ViewModels;

public class DersKartiVM
{
    public int AcilisId { get; set; }
    public string Kod { get; set; } = "";
    public string Ad { get; set; } = "";
    public string BolumAd { get; set; } = "";
    public List<string> Egitmenler { get; set; } = [];
    public int OgrenciSayisi { get; set; }
    public List<SinavTuru> GirilenSinavlar { get; set; } = [];
    public bool Yazabilir { get; set; }
}

public class PanoVM
{
    public Donem? Donem { get; set; }

    /// <summary>Kullanıcının eğitmeni olduğu dersler (okuma + yazma).</summary>
    public List<DersKartiVM> Derslerim { get; set; } = [];

    /// <summary>Bölüm başkanı / dekan için yalnızca görüntülenen diğer dersler.</summary>
    public List<DersKartiVM> GozetimDersleri { get; set; } = [];
    public string? GozetimBasligi { get; set; }

    public int BekleyenOnaySayisi { get; set; }

    /// <summary>Dekan için: onay bekleyen optik format önerisi var mı?</summary>
    public bool BekleyenOptikFormat { get; set; }
}

public class SifreTalebiSatiriVM
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string? Bolum { get; set; }
    public DateTime TalepTarihi { get; set; }
    public OnayDurumu Durum { get; set; }
    public string? KararVeren { get; set; }
    public DateTime? KararTarihi { get; set; }
    public bool Kullanildi { get; set; }
}

public class SifreTalepleriVM
{
    public List<SifreTalebiSatiriVM> Bekleyenler { get; set; } = [];
    public List<SifreTalebiSatiriVM> Gecmis { get; set; } = [];
}
