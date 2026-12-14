using ClosedXML.Excel;
using SinavAnaliz.Services.Analiz;

namespace SinavAnaliz.Services.Dosya;

/// <summary>Rapora eklenen yüksek / orta / düşük başarılı örnek kâğıtların Excel dökümü.</summary>
public static class OrnekKagitExceli
{
    public static byte[] Olustur(IReadOnlyList<OrnekKagitGrubu> gruplar)
    {
        using var kitap = new XLWorkbook();
        var s = kitap.AddWorksheet("Örnek kâğıtlar");
        var soruSayisi = gruplar.SelectMany(g => g.Kagitlar).Select(k => k.Sorular.Count).DefaultIfEmpty(0).Max();
        string[] sabit = ["Grup", "Numara", "Ad soyad", "Puan", "Doğru", "Yanlış", "Boş"];
        for (var i = 0; i < sabit.Length; i++) s.Cell(1, i + 1).Value = sabit[i];
        for (var i = 0; i < soruSayisi; i++) s.Cell(1, sabit.Length + i + 1).Value = $"S{i + 1}";
        s.Row(1).Style.Font.Bold = true;

        var r = 2;
        foreach (var g in gruplar)
        foreach (var k in g.Kagitlar)
        {
            s.Cell(r, 1).Value = g.Grup;
            s.Cell(r, 2).Value = k.Numara;
            s.Cell(r, 3).Value = k.AdSoyad;
            s.Cell(r, 4).Value = k.Toplam;
            s.Cell(r, 5).Value = k.DogruSayisi;
            s.Cell(r, 6).Value = k.YanlisSayisi;
            s.Cell(r, 7).Value = k.BosSayisi;
            for (var i = 0; i < k.Sorular.Count; i++)
            {
                var q = k.Sorular[i];
                var hucre = s.Cell(r, sabit.Length + i + 1);
                // Çoktan seçmelide işaretlenen şık, açık uçluda alınan puan; doğru yeşil, yanlış kırmızı.
                hucre.Value = q.Dogru != null ? (q.Cevap ?? "boş") : q.Puan.ToString("0.##");
                if (q.Iptal) hucre.Style.Fill.BackgroundColor = XLColor.LightGray;
                else if (q.Puan >= q.MaxPuan && q.MaxPuan > 0) hucre.Style.Fill.BackgroundColor = XLColor.FromHtml("#d1f0dc");
                else if (q.Dogru == null || q.Cevap != null) hucre.Style.Fill.BackgroundColor = XLColor.FromHtml("#f8d7da");
            }
            r++;
        }
        if (gruplar.SelectMany(g => g.Kagitlar).FirstOrDefault() is { } ilk && ilk.Sorular.Any(q => q.Dogru != null))
        {
            s.Cell(r + 1, 3).Value = "Cevap anahtarı (A)";
            for (var i = 0; i < ilk.Sorular.Count; i++) s.Cell(r + 1, sabit.Length + i + 1).Value = ilk.Sorular[i].Dogru;
            s.Row(r + 1).Style.Font.Bold = true;
        }
        s.Columns().AdjustToContents(1, 200, 4, 40);
        s.SheetView.FreezeRows(1);
        using var bellek = new MemoryStream();
        kitap.SaveAs(bellek);
        return bellek.ToArray();
    }
}
