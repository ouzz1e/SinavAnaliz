using ClosedXML.Excel;

namespace SinavAnaliz.Services.Dosya;

/// <param name="Puan">Sınava girmeyen için null (hücre boş bırakılır).</param>
public record ObisNotSatiri(string Numara, string AdSoyad, decimal? Puan);

/// <summary>
/// OBİS'e yüklenecek sınav notu dosyası. Düzen, OBİS'ten indirilen sınıf listesiyle aynıdır
/// (hocanın verdiği örnek: OGRENCINO | ADSOYAD | SINAVNOTU, başlık ilk satırda, numara sayı hücresinde).
/// </summary>
public static class ObisNotDosyasi
{
    public static byte[] Olustur(IEnumerable<ObisNotSatiri> satirlar)
    {
        using var kitap = new XLWorkbook();
        var s = kitap.AddWorksheet("Sayfa1");
        s.Cell(1, 1).Value = "OGRENCINO";
        s.Cell(1, 2).Value = "ADSOYAD";
        s.Cell(1, 3).Value = "SINAVNOTU";

        var r = 2;
        foreach (var n in satirlar)
        {
            // OBİS listesindeki gibi sayı; baştaki sıfır kaybolacaksa metin olarak yazılır
            if (n.Numara.Length > 0 && n.Numara[0] != '0' && long.TryParse(n.Numara, out var sayi))
                s.Cell(r, 1).Value = sayi;
            else
                s.Cell(r, 1).SetValue(n.Numara);
            s.Cell(r, 2).Value = n.AdSoyad;
            if (Yuvarla(n.Puan) is int puan) s.Cell(r, 3).Value = puan;
            r++;
        }
        s.Columns().AdjustToContents();

        using var akis = new MemoryStream();
        kitap.SaveAs(akis);
        return akis.ToArray();
    }

    /// <summary>OBİS sınav notunu tam sayı alır; buçuklar yukarı yuvarlanır (başarı notuyla aynı kural).</summary>
    public static int? Yuvarla(decimal? puan) =>
        puan is decimal p ? (int)Math.Round(p, 0, MidpointRounding.AwayFromZero) : null;
}
