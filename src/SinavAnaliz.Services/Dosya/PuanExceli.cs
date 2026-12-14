using System.Globalization;
using ClosedXML.Excel;

namespace SinavAnaliz.Services.Dosya;

public record PuanExceliOgrencisi(string Numara, string AdSoyad, bool Girmedi, IReadOnlyDictionary<int, decimal?> Puanlar);

public record PuanExceliSatiri(int SatirNo, string Numara, bool Girmedi, Dictionary<int, decimal?> Puanlar);

/// <summary>
/// Açık uçlu sınav puanlarını Excel'le girmek için şablon üretir ve doldurulmuş şablonu okur.
/// Hoca kâğıtları okurken puanları Excel'e yazıp tek seferde yükleyebilir.
/// Düzen: A Numara | B Ad soyad | C Girmedi ("X") | D… S1, S2… (başlıkta sorunun değeri)
/// </summary>
public static class PuanExceli
{
    private const int IlkSoruSutunu = 4;
    private const int BaslikSatiri = 3;

    public static byte[] SablonOlustur(string baslik, IReadOnlyList<(int No, decimal MaxPuan)> sorular, IReadOnlyList<PuanExceliOgrencisi> ogrenciler)
    {
        using var kitap = new XLWorkbook();
        var s = kitap.AddWorksheet("Puanlar");

        s.Cell(1, 1).Value = baslik;
        s.Cell(1, 1).Style.Font.Bold = true;
        s.Cell(2, 1).Value = "Girmedi sütununa X yazın. Puanları soru değerini aşmayacak şekilde girin; numara sütununu değiştirmeyin.";
        s.Cell(2, 1).Style.Font.Italic = true;
        s.Cell(2, 1).Style.Font.FontColor = XLColor.Gray;

        s.Cell(BaslikSatiri, 1).Value = "Numara";
        s.Cell(BaslikSatiri, 2).Value = "Ad soyad";
        s.Cell(BaslikSatiri, 3).Value = "Girmedi";
        for (var i = 0; i < sorular.Count; i++)
            s.Cell(BaslikSatiri, IlkSoruSutunu + i).Value = $"S{sorular[i].No} ({sorular[i].MaxPuan.ToString("0.##", CultureInfo.InvariantCulture)})";
        var toplamSutunu = IlkSoruSutunu + sorular.Count;
        s.Cell(BaslikSatiri, toplamSutunu).Value = "Toplam";
        s.Range(BaslikSatiri, 1, BaslikSatiri, toplamSutunu).Style.Font.Bold = true;
        s.Range(BaslikSatiri, 1, BaslikSatiri, toplamSutunu).Style.Fill.BackgroundColor = XLColor.FromHtml("#E8EEF8");

        for (var r = 0; r < ogrenciler.Count; r++)
        {
            var o = ogrenciler[r];
            var satir = BaslikSatiri + 1 + r;
            s.Cell(satir, 1).SetValue(o.Numara);           // metin: baştaki sıfırlar kaybolmasın
            s.Cell(satir, 2).Value = o.AdSoyad;
            if (o.Girmedi) s.Cell(satir, 3).Value = "X";
            for (var i = 0; i < sorular.Count; i++)
            {
                var hucre = s.Cell(satir, IlkSoruSutunu + i);
                if (o.Puanlar.TryGetValue(sorular[i].No, out var p) && p != null) hucre.Value = p.Value;
                // Excel'de hatalı girişi önlemek için 0..soru değeri doğrulaması
                hucre.CreateDataValidation().Decimal.Between(0, (double)sorular[i].MaxPuan);
            }
            s.Cell(satir, toplamSutunu).FormulaA1 = sorular.Count == 0 ? "0"
                : $"SUM({s.Cell(satir, IlkSoruSutunu).Address}:{s.Cell(satir, toplamSutunu - 1).Address})";
        }

        s.Column(1).Width = 13;
        s.Column(2).Width = 28;
        s.Column(3).Width = 9;
        for (var i = 0; i <= sorular.Count; i++) s.Column(IlkSoruSutunu + i).Width = 10;
        s.SheetView.FreezeRows(BaslikSatiri);
        s.SheetView.FreezeColumns(2);

        using var akis = new MemoryStream();
        kitap.SaveAs(akis);
        return akis.ToArray();
    }

    /// <summary>Doldurulmuş şablonu okur. Sütunlar başlıktaki "S{no}" ifadesinden bulunur.</summary>
    public static (List<PuanExceliSatiri> Satirlar, List<string> Hatalar) Oku(Stream excel)
    {
        var satirlar = new List<PuanExceliSatiri>();
        var hatalar = new List<string>();

        XLWorkbook kitap;
        try { kitap = new XLWorkbook(excel); }
        catch (Exception)
        {
            hatalar.Add("Dosya okunamadı. Sistemden indirdiğiniz .xlsx şablonunu yükleyin.");
            return (satirlar, hatalar);
        }

        using (kitap)
        {
            var s = kitap.Worksheets.First();
            var baslikSatiri = Enumerable.Range(1, 10).FirstOrDefault(r => s.Cell(r, 1).GetString().Trim() == "Numara");
            if (baslikSatiri == 0)
            {
                hatalar.Add("\"Numara\" başlığı bulunamadı. Sistemden indirdiğiniz şablonu kullanın.");
                return (satirlar, hatalar);
            }

            var soruSutunlari = new Dictionary<int, int>(); // sütun → soru no
            for (var c = IlkSoruSutunu; c <= s.LastColumnUsed()!.ColumnNumber(); c++)
            {
                var m = System.Text.RegularExpressions.Regex.Match(s.Cell(baslikSatiri, c).GetString(), @"^S(\d+)\b");
                if (m.Success) soruSutunlari[c] = int.Parse(m.Groups[1].Value);
            }

            var sonSatir = s.LastRowUsed()?.RowNumber() ?? baslikSatiri;
            for (var r = baslikSatiri + 1; r <= sonSatir; r++)
            {
                var numara = s.Cell(r, 1).GetFormattedString().Trim();
                if (numara.Length == 0) continue;

                var girmedi = s.Cell(r, 3).GetString().Trim().Length > 0;
                var puanlar = new Dictionary<int, decimal?>();
                foreach (var (sutun, no) in soruSutunlari)
                {
                    var hucre = s.Cell(r, sutun);
                    if (hucre.IsEmpty()) { puanlar[no] = null; continue; }
                    if (hucre.TryGetValue<double>(out var d)) { puanlar[no] = Math.Round((decimal)d, 2); continue; }

                    var metin = hucre.GetString().Trim().Replace(',', '.');
                    if (decimal.TryParse(metin, NumberStyles.Number, CultureInfo.InvariantCulture, out var p)) puanlar[no] = p;
                    else hatalar.Add($"{r}. satır ({numara}), S{no}: \"{hucre.GetString()}\" sayı değil.");
                }
                satirlar.Add(new PuanExceliSatiri(r, numara, girmedi, puanlar));
            }
        }
        return (satirlar, hatalar);
    }
}
