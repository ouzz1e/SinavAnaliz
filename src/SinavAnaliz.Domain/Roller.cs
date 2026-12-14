namespace SinavAnaliz.Domain;

/// <summary>Sistemdeki rol adları. [Authorize(Roles = ...)] içinde bu sabitler kullanılır.</summary>
public static class Roller
{
    public const string SistemYoneticisi = "SistemYoneticisi";
    public const string Dekan = "Dekan";
    public const string BolumBaskani = "BolumBaskani";
    public const string OgretimElemani = "OgretimElemani";

    // Ekranlarda bu sırayla listelenir: en sık kullanılan rol önce.
    public static readonly string[] Tumu = [OgretimElemani, BolumBaskani, Dekan, SistemYoneticisi];

    public static string GorunenAd(string rol) => rol switch
    {
        SistemYoneticisi => "Bilgi İşlem Yöneticisi",
        Dekan => "Dekanlık",
        BolumBaskani => "Bölüm Başkanlığı",
        OgretimElemani => "Öğretim Elemanı",
        _ => rol
    };
}
