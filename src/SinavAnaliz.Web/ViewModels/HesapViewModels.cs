using System.ComponentModel.DataAnnotations;

namespace SinavAnaliz.Web.ViewModels;

public class GirisVM
{
    [Required(ErrorMessage = "E-posta gerekli.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "Kurumsal e-posta")]
    public string Eposta { get; set; } = "";

    [Required(ErrorMessage = "Şifre gerekli.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = "";

    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; }

    public string? DonusAdresi { get; set; }
}

public class SifreDegistirVM
{
    [Required(ErrorMessage = "Mevcut şifre gerekli.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mevcut şifre")]
    public string MevcutSifre { get; set; } = "";

    [Required(ErrorMessage = "Yeni şifre gerekli.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni şifre")]
    public string YeniSifre { get; set; } = "";

    [Required(ErrorMessage = "Yeni şifreyi tekrar girin.")]
    [DataType(DataType.Password)]
    [Compare(nameof(YeniSifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Yeni şifre (tekrar)")]
    public string YeniSifreTekrar { get; set; } = "";

    public bool Zorunlu { get; set; }
}

public class SifremiUnuttumVM
{
    [Required(ErrorMessage = "E-posta gerekli.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "Kurumsal e-posta")]
    public string Eposta { get; set; } = "";
}

public class TalepAlindiVM
{
    public string Eposta { get; set; } = "";
    public string TalepKodu { get; set; } = "";
}

public class SifreBelirleVM
{
    [Required(ErrorMessage = "E-posta gerekli.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "Kurumsal e-posta")]
    public string Eposta { get; set; } = "";

    [Required(ErrorMessage = "Talep kodu gerekli.")]
    [StringLength(8, MinimumLength = 8, ErrorMessage = "Talep kodu 8 karakterdir.")]
    [Display(Name = "Talep kodu")]
    public string TalepKodu { get; set; } = "";

    [Required(ErrorMessage = "Yeni şifre gerekli.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni şifre")]
    public string YeniSifre { get; set; } = "";

    [Required(ErrorMessage = "Yeni şifreyi tekrar girin.")]
    [DataType(DataType.Password)]
    [Compare(nameof(YeniSifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Yeni şifre (tekrar)")]
    public string YeniSifreTekrar { get; set; } = "";
}
