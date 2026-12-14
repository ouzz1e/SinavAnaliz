using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;

namespace SinavAnaliz.Services.Dosya;

public record ListedekiOgrenci(int SatirNo, string Numara, string AdSoyad);

public class SinifListesiSonucu
{
    public List<ListedekiOgrenci> Ogrenciler { get; } = [];
    public List<string> Uyarilar { get; } = [];

    /// <summary>Kullanıcıya gösterilecek: hangi sütunlar kullanıldı.</summary>
    public string? SutunBilgisi { get; set; }
}

/// <summary>
/// OBİS'ten indirilen sınıf listesi Excel'ini okur. Sütun sırası sabit varsayılmaz:
/// numara sütunu, en çok öğrenci numarası içeren sütundur; ad-soyad başlıktan ("Adı Soyadı" veya
/// ayrı "Adı" + "Soyadı") ya da numaranın sağındaki ilk metin sütunundan bulunur.
/// </summary>
public static partial class SinifListesiOkuyucu
{
    [GeneratedRegex(@"^\d{6,12}$")]
    private static partial Regex NumaraDeseni();

    /// <summary>"adı soyadı", "ad soyad", "ad-soyad", "adı/soyadı", OBİS'in "ADSOYAD" / "AD_SOYAD" başlığı</summary>
    [GeneratedRegex(@"\bad[ıi]?(\b.*|_?)soyad")]
    private static partial Regex AdSoyadBasligi();

    /// <summary>"adı", "ad", "öğrenci adı" — ama "soyadı" değil</summary>
    [GeneratedRegex(@"\bad[ıi]?\b")]
    private static partial Regex AdBasligi();

    private static readonly CultureInfo Tr = new("tr-TR");

    public static SinifListesiSonucu Oku(Stream excel)
    {
        var sonuc = new SinifListesiSonucu();

        XLWorkbook kitap;
        try { kitap = new XLWorkbook(excel); }
        catch (Exception)
        {
            sonuc.Uyarilar.Add("Dosya okunamadı. OBİS'ten indirilen .xlsx dosyasını yükleyin (eski .xls biçimi desteklenmez; Excel'de 'Farklı kaydet → .xlsx' yapın).");
            return sonuc;
        }

        using (kitap)
        {
            var sayfa = kitap.Worksheets.FirstOrDefault(s => s.RangeUsed() != null);
            if (sayfa == null)
            {
                sonuc.Uyarilar.Add("Excel dosyası boş.");
                return sonuc;
            }

            var alan = sayfa.RangeUsed()!;
            int ilkSatir = alan.FirstRow().RowNumber(), sonSatir = alan.LastRow().RowNumber();
            int ilkSutun = alan.FirstColumn().ColumnNumber(), sonSutun = alan.LastColumn().ColumnNumber();

            string Hucre(int r, int c) => sayfa.Cell(r, c).GetFormattedString().Trim();

            // 1) Numara sütunu: en çok numara benzeri değer içeren sütun
            var numaraSutunu = Enumerable.Range(ilkSutun, sonSutun - ilkSutun + 1)
                .Select(c => (Sutun: c, Sayi: Enumerable.Range(ilkSatir, sonSatir - ilkSatir + 1).Count(r => NumaraDeseni().IsMatch(Hucre(r, c)))))
                .OrderByDescending(x => x.Sayi).First();
            if (numaraSutunu.Sayi == 0)
            {
                sonuc.Uyarilar.Add("Dosyada öğrenci numarası sütunu bulunamadı.");
                return sonuc;
            }

            var ilkOgrenciSatiri = Enumerable.Range(ilkSatir, sonSatir - ilkSatir + 1)
                .First(r => NumaraDeseni().IsMatch(Hucre(r, numaraSutunu.Sutun)));

            // 2) Başlık satırı: ilk öğrenci satırının üstündeki satırlardan, metin içeren en yakını
            int? baslikSatiri = Enumerable.Range(ilkSatir, ilkOgrenciSatiri - ilkSatir).Reverse()
                .Cast<int?>()
                .FirstOrDefault(r => Enumerable.Range(ilkSutun, sonSutun - ilkSutun + 1).Any(c => Hucre(r!.Value, c).Length > 0));

            string Baslik(int c) => baslikSatiri is int b ? Hucre(b, c).ToLower(Tr) : "";

            var sutunlar = Enumerable.Range(ilkSutun, sonSutun - ilkSutun + 1).Where(c => c != numaraSutunu.Sutun).ToList();
            // "Adı Soyadı" tek sütun mu, yoksa ayrı "Adı" ve "Soyadı" mı? ("Soyadı" da "ad" içerdiği için kelime bazlı bakılır.)
            var adSoyadSutunu = sutunlar.FirstOrDefault(c => AdSoyadBasligi().IsMatch(Baslik(c)));
            var soyadSutunu = adSoyadSutunu == 0 ? sutunlar.FirstOrDefault(c => Baslik(c).Contains("soyad")) : 0;
            var adSutunu = adSoyadSutunu == 0 ? sutunlar.FirstOrDefault(c => c != soyadSutunu && AdBasligi().IsMatch(Baslik(c))) : 0;

            if (adSoyadSutunu == 0 && (adSutunu == 0 || soyadSutunu == 0))
            {
                // Başlıktan anlaşılamadı: numaranın sağındaki ilk metin sütunu
                adSoyadSutunu = sutunlar.Where(c => c > numaraSutunu.Sutun)
                    .FirstOrDefault(c => Hucre(ilkOgrenciSatiri, c).Any(char.IsLetter));
                adSutunu = soyadSutunu = 0;
                if (adSoyadSutunu == 0)
                {
                    sonuc.Uyarilar.Add("Ad soyad sütunu bulunamadı.");
                    return sonuc;
                }
            }

            sonuc.SutunBilgisi = adSoyadSutunu != 0
                ? $"Numara: {Harf(numaraSutunu.Sutun)} sütunu, Ad soyad: {Harf(adSoyadSutunu)} sütunu"
                : $"Numara: {Harf(numaraSutunu.Sutun)}, Adı: {Harf(adSutunu)}, Soyadı: {Harf(soyadSutunu)} sütunu";

            // 3) Öğrenciler
            var gorulen = new HashSet<string>();
            for (var r = ilkOgrenciSatiri; r <= sonSatir; r++)
            {
                var numara = Hucre(r, numaraSutunu.Sutun);
                if (numara.Length == 0) continue;
                if (!NumaraDeseni().IsMatch(numara))
                {
                    if (Enumerable.Range(ilkSutun, sonSutun - ilkSutun + 1).Any(c => Hucre(r, c).Length > 0))
                        sonuc.Uyarilar.Add($"{r}. satır atlandı: \"{numara}\" geçerli bir numara değil.");
                    continue;
                }

                var adSoyad = adSoyadSutunu != 0
                    ? Hucre(r, adSoyadSutunu)
                    : $"{Hucre(r, adSutunu)} {Hucre(r, soyadSutunu)}";
                adSoyad = string.Join(' ', adSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries));

                if (!gorulen.Add(numara))
                {
                    sonuc.Uyarilar.Add($"{numara} numarası listede iki kez var ({r}. satır atlandı).");
                    continue;
                }
                if (adSoyad.Length == 0)
                    sonuc.Uyarilar.Add($"{r}. satırda ({numara}) ad soyad boş.");

                sonuc.Ogrenciler.Add(new ListedekiOgrenci(r, numara, adSoyad));
            }
        }

        return sonuc;
    }

    private static string Harf(int sutun) => XLHelper.GetColumnLetterFromNumber(sutun);
}
