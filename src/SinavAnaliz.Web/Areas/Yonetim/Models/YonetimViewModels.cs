using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Web.Areas.Yonetim.Models;

// ---------- Genel bakış ----------

public class AnaVM
{
    public SinavAnaliz.Services.Yetki.YonetimKapsami Kapsam { get; set; } = null!;
    public int BekleyenRaporSayisi { get; set; }
    public bool OptikTaslakVar { get; set; }
    public int BolognasizBolumSayisi { get; set; }
    public bool YapayZekaTanimli { get; set; }
    public Donem? AktifDonem { get; set; }
    public int KullaniciSayisi { get; set; }
    public int PasifKullaniciSayisi { get; set; }
    public int BolumSayisi { get; set; }
    public int DersSayisi { get; set; }
    public int AktifDonemAcilisSayisi { get; set; }
    public int EgitmensizAcilisSayisi { get; set; }
    public int BekleyenSifreTalebi { get; set; }
}

// ---------- Kullanıcılar ----------

public class KullaniciSatiriVM
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public string? Unvan { get; set; }
    public string Eposta { get; set; } = "";
    public string? Bolum { get; set; }
    public List<string> Roller { get; set; } = [];
    public bool Aktif { get; set; }
    public bool SifreDegistirmeli { get; set; }
}

public class KullaniciListesiVM
{
    public List<KullaniciSatiriVM> Kullanicilar { get; set; } = [];
    public string? Arama { get; set; }
    public string? Rol { get; set; }
    public int? BolumId { get; set; }
    public List<SelectListItem> Bolumler { get; set; } = [];
    public IReadOnlyList<string> AtanabilirRoller { get; set; } = [];
}

public class KullaniciFormVM
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Ad soyad gerekli."), StringLength(100)]
    [Display(Name = "Ad soyad")]
    public string AdSoyad { get; set; } = "";

    [StringLength(50)]
    [Display(Name = "Unvan")]
    public string? Unvan { get; set; }

    [Required(ErrorMessage = "E-posta gerekli."), EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "Kurumsal e-posta")]
    public string Eposta { get; set; } = "";

    [Display(Name = "Bölüm")]
    public int? BolumId { get; set; }

    public List<string> Roller { get; set; } = [];

    [Display(Name = "Hesap aktif")]
    public bool Aktif { get; set; } = true;

    public List<SelectListItem> Bolumler { get; set; } = [];
    public static readonly string[] Unvanlar = ["Prof. Dr.", "Doç. Dr.", "Dr. Öğr. Üyesi", "Öğr. Gör. Dr.", "Öğr. Gör.", "Arş. Gör. Dr.", "Arş. Gör."];

    /// <summary>Formu açan yöneticinin verebileceği roller; diğerleri formda görünmez ve değişmez.</summary>
    public IReadOnlyList<string> AtanabilirRoller { get; set; } = [];
}

/// <summary>Geçici şifre yalnızca bir kez, bu ekranda gösterilir.</summary>
public class GeciciSifreVM
{
    public int KullaniciId { get; set; }
    public string AdSoyad { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string GeciciSifre { get; set; } = "";
    public bool YeniKullanici { get; set; }
}

// ---------- Bologna'dan toplu hesap ----------

/// <summary>Toplu hesap ekranı: bölüm seçimi ve Bologna koordinatörlerinden hesap adayları.</summary>
public class BolognaHesapVM
{
    public int? BolumId { get; set; }
    public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Bolumler { get; set; } = [];
    /// <summary>Bölüm başkanı yalnızca kendi bölümü için açar; dekan ve bilgi işlem bölüm seçer.</summary>
    public bool BolumSecilebilir { get; set; }
    public List<SinavAnaliz.Services.Bologna.BolognaHesapAdayi>? Adaylar { get; set; }
    public string? Hata { get; set; }
}

/// <summary>Formdan gelen bir aday satırı (e-posta düzeltilmiş olabilir).</summary>
public class BolognaHesapGirdisi
{
    public bool Sec { get; set; }
    public string AdSoyad { get; set; } = "";
    public string? Unvan { get; set; }
    public string Eposta { get; set; } = "";
}

public record TopluHesapSatiri(string AdSoyad, string Eposta, string? GeciciSifre, string? Hata);

// ---------- Fakülte / Bölüm ----------

public class KurumVM
{
    public bool FakulteYonetebilir { get; set; }
    public List<FakulteSatiriVM> Fakulteler { get; set; } = [];
}

public class FakulteSatiriVM
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public List<BolumSatiriVM> Bolumler { get; set; } = [];
}

public class BolumSatiriVM
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public string? BolognaAdresi { get; set; }
    public int DersSayisi { get; set; }
    public int KullaniciSayisi { get; set; }
}

// ---------- Dönemler ----------

public class DonemSatiriVM
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public bool Aktif { get; set; }
    public bool Kapali { get; set; }
    public int AcilisSayisi { get; set; }
    public int SinavSayisi { get; set; }
}

public class DonemlerVM
{
    public List<DonemSatiriVM> Donemler { get; set; } = [];
    public string OnerilenAkademikYil { get; set; } = "";
    public Yariyil OnerilenYariyil { get; set; }
}

// ---------- Dersler ----------

public class DersSatiriVM
{
    public int Id { get; set; }
    public string Kod { get; set; } = "";
    public string Ad { get; set; } = "";
    public string Bolum { get; set; } = "";
    public int? Sinif { get; set; }
    public Yariyil? Yariyil { get; set; }
    public bool? Zorunlu { get; set; }
    public int? Akts { get; set; }
    public bool Bologna { get; set; }
    public int AcilisSayisi { get; set; }
}

public class BolognaDersAktarimVM
{
    public Donem Donem { get; set; } = null!;
    public string BolumAdi { get; set; } = "";
    public List<SinavAnaliz.Services.Bologna.BolognaDersSatiri> Satirlar { get; set; } = [];
    public string? Hata { get; set; }

    /// <summary>Gösterilen yarıyıl: "guz", "bahar" ya da "hepsi".</summary>
    public string Yariyil { get; set; } = "hepsi";
}

public class DersKataloguVM
{
    public List<DersSatiriVM> Dersler { get; set; } = [];
    public int? BolumId { get; set; }
    public string? Arama { get; set; }
    public List<SelectListItem> Bolumler { get; set; } = [];
}

public class DersFormVM
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Bölüm seçin.")]
    [Display(Name = "Bölüm")]
    public int? BolumId { get; set; }

    [Required(ErrorMessage = "Ders kodu gerekli."), StringLength(20)]
    [Display(Name = "Ders kodu")]
    public string Kod { get; set; } = "";

    [Required(ErrorMessage = "Ders adı gerekli."), StringLength(200)]
    [Display(Name = "Ders adı")]
    public string Ad { get; set; } = "";

    public List<SelectListItem> Bolumler { get; set; } = [];
}

public class AcilisSatiriVM
{
    public int Id { get; set; }
    public string Kod { get; set; } = "";
    public string Ad { get; set; } = "";
    public string Bolum { get; set; } = "";
    public List<string> Egitmenler { get; set; } = [];
    public int OgrenciSayisi { get; set; }
    public int SinavSayisi { get; set; }
    public int CiktiSayisi { get; set; }
}

public class AcilislarVM
{
    public Donem Donem { get; set; } = null!;
    public List<AcilisSatiriVM> Acilislar { get; set; } = [];

    /// <summary>Bu dönemde henüz açılmamış dersler (yeni açılış formu için).</summary>
    public List<SelectListItem> AcilabilirDersler { get; set; } = [];
    public List<SelectListItem> EgitmenAdaylari { get; set; } = [];

    /// <summary>Kopyalama için diğer dönemler.</summary>
    public List<SelectListItem> KaynakDonemler { get; set; } = [];
}

public class EgitmenSecimiVM
{
    public int AcilisId { get; set; }
    public string DersKodu { get; set; } = "";
    public string DersAdi { get; set; } = "";
    public string DonemAdi { get; set; } = "";
    public List<EgitmenAdayiVM> Adaylar { get; set; } = [];
}

public class EgitmenAdayiVM
{
    public int Id { get; set; }
    public string GorunenAd { get; set; } = "";
    public string? Bolum { get; set; }
    public bool Secili { get; set; }
}

public class NotKurallariVM
{
    public int VizeYuzdesi { get; set; }
    public int FinalYuzdesi { get; set; }
    public int CiktiBasariEsigi { get; set; }
    public int EnFazlaBonus { get; set; }
    public DateTime? GuncellemeTarihi { get; set; }
    public List<SinavAnaliz.Services.Yonetim.HarfAraligiGirdisi> Araliklar { get; set; } = [];
}
