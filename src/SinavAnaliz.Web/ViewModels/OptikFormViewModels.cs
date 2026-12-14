using System.ComponentModel.DataAnnotations;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Services.Dosya;

namespace SinavAnaliz.Web.ViewModels;

public class OptikFormlarVM
{
    public OptikFormSablonu? Yururlukte { get; set; }
    public OptikFormSablonu? Bekleyen { get; set; }
    public List<OptikFormSablonu> Gecmis { get; set; } = [];
    public bool Dekan { get; set; }
    public bool OnerebilirMi { get; set; }
}

/// <summary>Öneri formu. Varlığı doğrudan bağlamak yerine yalnızca bu alanlar formdan alınır.</summary>
public class OptikFormOneriVM
{
    [Required(ErrorMessage = "Formata bir ad verin."), StringLength(100)]
    [Display(Name = "Format adı")]
    public string Ad { get; set; } = "";

    [StringLength(500)]
    [Display(Name = "Açıklama / değişiklik gerekçesi")]
    public string? Aciklama { get; set; }

    [Range(0, 499)] public int NumaraBaslangic { get; set; }
    [Range(1, 20)] public int NumaraUzunluk { get; set; } = 9;
    [Range(0, 499)] public int SinavTuruBaslangic { get; set; }
    [Range(0, 1)] public int SinavTuruUzunluk { get; set; } = 1;
    [Range(0, 499)] public int AdSoyadBaslangic { get; set; }
    [Range(0, 60)] public int AdSoyadUzunluk { get; set; } = 20;
    [Range(0, 499)] public int KitapcikBaslangic { get; set; }
    [Range(0, 1)] public int KitapcikUzunluk { get; set; } = 1;
    [Range(0, 499)] public int CevapBaslangic { get; set; }
    [Range(1, 200)] public int CevapUzunluk { get; set; } = 50;

    [Required(ErrorMessage = "Cevap anahtarı numarası gerekli.")]
    [Display(Name = "Cevap anahtarı formunun numarası")]
    public string CevapAnahtariNumarasi { get; set; } = "000000000";

    public static OptikFormOneriVM Sablondan(OptikFormSablonu s) => new()
    {
        Ad = s.Ad, Aciklama = null,
        NumaraBaslangic = s.NumaraBaslangic, NumaraUzunluk = s.NumaraUzunluk,
        SinavTuruBaslangic = s.SinavTuruBaslangic, SinavTuruUzunluk = s.SinavTuruUzunluk,
        AdSoyadBaslangic = s.AdSoyadBaslangic, AdSoyadUzunluk = s.AdSoyadUzunluk,
        KitapcikBaslangic = s.KitapcikBaslangic, KitapcikUzunluk = s.KitapcikUzunluk,
        CevapBaslangic = s.CevapBaslangic, CevapUzunluk = s.CevapUzunluk,
        CevapAnahtariNumarasi = s.CevapAnahtariNumarasi
    };

    public OptikFormSablonu Sablona() => new()
    {
        Ad = Ad, Aciklama = Aciklama,
        NumaraBaslangic = NumaraBaslangic, NumaraUzunluk = NumaraUzunluk,
        SinavTuruBaslangic = SinavTuruBaslangic, SinavTuruUzunluk = SinavTuruUzunluk,
        AdSoyadBaslangic = AdSoyadBaslangic, AdSoyadUzunluk = AdSoyadUzunluk,
        KitapcikBaslangic = KitapcikBaslangic, KitapcikUzunluk = KitapcikUzunluk,
        CevapBaslangic = CevapBaslangic, CevapUzunluk = CevapUzunluk,
        CevapAnahtariNumarasi = CevapAnahtariNumarasi
    };
}

public class OptikDenemeVM
{
    public List<OptikFormSablonu> Sablonlar { get; set; } = [];
    public int? SablonId { get; set; }
    public string? DosyaAdi { get; set; }
    public OptikOkumaSonucu? Sonuc { get; set; }
}
