using System.ComponentModel.DataAnnotations;

namespace SinavAnaliz.Domain.Enums;

public enum Yariyil
{
    [Display(Name = "Güz")] Guz = 1,
    [Display(Name = "Bahar")] Bahar = 2,
    [Display(Name = "Yaz")] Yaz = 3
}

/// <summary>Optik formdaki sınav türü hanesi bu değerlerle eşleşir (1/2/3).</summary>
public enum SinavTuru
{
    [Display(Name = "Vize")] Vize = 1,
    [Display(Name = "Final")] Final = 2,
    [Display(Name = "Bütünleme")] Butunleme = 3
}

public enum DegerlendirmeGrubu
{
    [Display(Name = "Ara sınav (yarıyıl içi) grubu")] AraSinav = 1,
    [Display(Name = "Yarıyıl sonu (final / bütünleme) grubu")] Final = 2
}

public enum SoruTipi
{
    [Display(Name = "Çoktan seçmeli")] CoktanSecmeli = 1,
    [Display(Name = "Açık uçlu")] AcikUclu = 2
}

public enum OgretimTuru
{
    [Display(Name = "Normal Öğretim")] NormalOgretim = 1,
    [Display(Name = "İkinci Öğretim")] IkinciOgretim = 2
}

/// <summary>Sınav sihirbazında hangi adıma kadar gelindiği.</summary>
public enum SinavDurumu
{
    [Display(Name = "Dosyalar bekleniyor")] Taslak = 0,
    [Display(Name = "Cevap anahtarı")] CevapAnahtari = 1,
    [Display(Name = "Eşleştirme")] Eslestirme = 2,
    [Display(Name = "Puanlar")] Puanlar = 3,
    [Display(Name = "Öğrenme çıktıları")] OgrenmeCiktilari = 4,
    [Display(Name = "Tamamlandı")] Tamamlandi = 5
}

/// <summary>
/// Sınav analiz raporunun bölüm başkanlığına gönderim durumu. Taslak rapor bölüm başkanınca görülmez; öğretim elemanı
/// inceleyip "Bölüm Başkanlığına Gönder" dedikten sonra açılır.
/// </summary>
public enum RaporDurumu
{
    [Display(Name = "Taslak")] Taslak = 0,
    [Display(Name = "Gönderildi")] Gonderildi = 1,
    [Display(Name = "Revizyon istendi")] RevizyonIstendi = 2,
    [Display(Name = "İncelendi")] Incelendi = 3
}

public enum OnayDurumu
{
    [Display(Name = "Onay bekliyor")] Beklemede = 0,
    [Display(Name = "Onaylandı")] Onaylandi = 1,
    [Display(Name = "Reddedildi")] Reddedildi = 2
}

public enum EslesmeKaynagi
{
    [Display(Name = "Elle")] Manuel = 0,
    [Display(Name = "Yapay zekâ")] YapayZeka = 1
}

public enum YapayZekaSaglayici
{
    [Display(Name = "Kapalı (kural tabanlı analiz)")] Yok = 0,
    [Display(Name = "Anthropic Claude")] Anthropic = 1,
    [Display(Name = "OpenAI uyumlu (OpenAI, Gemini, Groq, Ollama…)")] OpenAiUyumlu = 2,
    [Display(Name = "Google Gemini")] Gemini = 3
}
