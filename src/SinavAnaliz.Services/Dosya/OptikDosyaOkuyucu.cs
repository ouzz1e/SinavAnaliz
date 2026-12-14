using System.Text;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Services.Dosya;

/// <summary>Optik dosyasındaki bir öğrencinin (veya cevap anahtarının) satırı.</summary>
public record OptikSatir(
    int SatirNo,
    string Numara,
    string? SinavTuruKodu,
    string AdSoyad,
    string? Kitapcik,
    string Cevaplar,
    string Ham)
{
    public SinavTuru? SinavTuru =>
        int.TryParse(SinavTuruKodu, out var k) && Enum.IsDefined(typeof(SinavTuru), k) ? (SinavTuru)k : null;
}

public class OptikOkumaSonucu
{
    public List<OptikSatir> Ogrenciler { get; } = [];

    /// <summary>Hocanın doldurduğu cevap anahtarı formları (kitapçık başına bir tane beklenir).</summary>
    public List<OptikSatir> CevapAnahtarlari { get; } = [];

    public List<string> Uyarilar { get; } = [];
    public string Kodlama { get; set; } = "";

    /// <summary>Dosyadaki en uzun cevap dizisinin uzunluğu — soru sayısı için öneri.</summary>
    public int EnUzunCevap => Ogrenciler.Concat(CevapAnahtarlari).Select(s => s.Cevaplar.Length).DefaultIfEmpty(0).Max();
}

/// <summary>
/// Optik okuyucunun ürettiği sabit genişlikli .txt dosyasını, onaylı <see cref="OptikFormSablonu"/>'na göre okur.
/// Satır düzeni koda gömülü değildir; format değişirse yalnızca şablon güncellenir.
/// </summary>
public static class OptikDosyaOkuyucu
{
    static OptikDosyaOkuyucu() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static OptikOkumaSonucu Oku(byte[] icerik, OptikFormSablonu sablon)
    {
        var (metin, kodlama) = MetneCevir(icerik);
        var sonuc = new OptikOkumaSonucu { Kodlama = kodlama };

        var satirlar = metin.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var gorulenNumaralar = new Dictionary<string, int>();

        for (var i = 0; i < satirlar.Length; i++)
        {
            var ham = satirlar[i].TrimEnd();
            if (ham.Length == 0) continue;
            var satirNo = i + 1;

            var numara = Al(ham, sablon.NumaraBaslangic, sablon.NumaraUzunluk).Trim();
            var satir = new OptikSatir(
                satirNo,
                numara,
                BosIseNull(Al(ham, sablon.SinavTuruBaslangic, sablon.SinavTuruUzunluk)),
                BoslukTemizle(Al(ham, sablon.AdSoyadBaslangic, sablon.AdSoyadUzunluk)),
                BosIseNull(Al(ham, sablon.KitapcikBaslangic, sablon.KitapcikUzunluk))?.ToUpperInvariant(),
                Al(ham, sablon.CevapBaslangic, sablon.CevapUzunluk).TrimEnd().ToUpperInvariant(),
                ham);

            if (ham.Length < sablon.CevapBaslangic)
                sonuc.Uyarilar.Add($"{satirNo}. satır beklenenden kısa ({ham.Length} karakter); cevap alanına ulaşmıyor.");

            if (numara == sablon.CevapAnahtariNumarasi)
            {
                sonuc.CevapAnahtarlari.Add(satir);
                continue;
            }

            if (numara.Length == 0 || !numara.All(char.IsDigit))
                sonuc.Uyarilar.Add($"{satirNo}. satırda öğrenci numarası okunamadı: \"{numara}\".");
            else if (gorulenNumaralar.TryGetValue(numara, out var ilkSatir))
                sonuc.Uyarilar.Add($"{numara} numarası iki kez var ({ilkSatir}. ve {satirNo}. satır).");
            else
                gorulenNumaralar[numara] = satirNo;

            sonuc.Ogrenciler.Add(satir);
        }

        var anahtarKitapciklari = sonuc.CevapAnahtarlari.GroupBy(a => a.Kitapcik ?? "").Where(g => g.Count() > 1);
        foreach (var g in anahtarKitapciklari)
            sonuc.Uyarilar.Add($"{(g.Key == "" ? "Kitapçıksız" : g.Key + " kitapçığı")} için birden fazla cevap anahtarı satırı var; ilki kullanılacak.");

        return sonuc;
    }

    /// <summary>Şablonun alanları satıra sığıyor ve birbiriyle çakışmıyor mu?</summary>
    public static List<string> SablonuDogrula(OptikFormSablonu s)
    {
        var hatalar = new List<string>();
        var alanlar = new (string Ad, int Bas, int Uzunluk, bool Zorunlu)[]
        {
            ("Öğrenci numarası", s.NumaraBaslangic, s.NumaraUzunluk, true),
            ("Sınav türü", s.SinavTuruBaslangic, s.SinavTuruUzunluk, false),
            ("Ad soyad", s.AdSoyadBaslangic, s.AdSoyadUzunluk, false),
            ("Kitapçık", s.KitapcikBaslangic, s.KitapcikUzunluk, false),
            ("Cevaplar", s.CevapBaslangic, s.CevapUzunluk, true),
        };

        foreach (var a in alanlar)
        {
            if (a.Bas < 0) hatalar.Add($"{a.Ad}: başlangıç 0'dan küçük olamaz.");
            if (a.Uzunluk < 0 || (a.Zorunlu && a.Uzunluk == 0)) hatalar.Add($"{a.Ad}: uzunluk geçersiz.");
            if (a.Bas + a.Uzunluk > 500) hatalar.Add($"{a.Ad}: satır 500 karakteri aşıyor.");
        }
        if (s.CevapUzunluk > 200) hatalar.Add("Cevap alanı en fazla 200 soru olabilir.");
        if (s.KitapcikUzunluk > 1) hatalar.Add("Kitapçık alanı tek karakter olmalı.");
        if (s.SinavTuruUzunluk > 1) hatalar.Add("Sınav türü alanı tek karakter olmalı.");
        if (string.IsNullOrWhiteSpace(s.CevapAnahtariNumarasi) || s.CevapAnahtariNumarasi.Length != s.NumaraUzunluk)
            hatalar.Add($"Cevap anahtarı numarası, numara alanı uzunluğunda ({s.NumaraUzunluk} karakter) olmalı.");

        var dolu = alanlar.Where(a => a.Uzunluk > 0).OrderBy(a => a.Bas).ToList();
        for (var i = 1; i < dolu.Count; i++)
        {
            var onceki = dolu[i - 1];
            if (dolu[i].Bas < onceki.Bas + onceki.Uzunluk)
                hatalar.Add($"\"{onceki.Ad}\" ile \"{dolu[i].Ad}\" alanları çakışıyor.");
        }
        return hatalar;
    }

    /// <summary>
    /// Önce katı UTF-8 dener; geçersiz bayt varsa Türkçe Windows kodlaması (1254) kabul edilir.
    /// Optik okuyucu yazılımları genellikle 1254 üretir; UTF-8 sanılırsa "ş, ğ, ı" bozulur.
    /// </summary>
    public static (string Metin, string Kodlama) MetneCevir(byte[] icerik)
    {
        var bomUzunlugu = icerik is [0xEF, 0xBB, 0xBF, ..] ? 3 : 0;
        try
        {
            var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            return (utf8.GetString(icerik, bomUzunlugu, icerik.Length - bomUzunlugu), "UTF-8");
        }
        catch (DecoderFallbackException)
        {
            return (Encoding.GetEncoding(1254).GetString(icerik), "Windows-1254 (Türkçe)");
        }
    }

    private static string Al(string satir, int bas, int uzunluk)
    {
        if (uzunluk <= 0 || bas >= satir.Length) return "";
        return satir.Substring(bas, Math.Min(uzunluk, satir.Length - bas));
    }

    private static string? BosIseNull(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static string BoslukTemizle(string s) =>
        string.Join(' ', s.Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
