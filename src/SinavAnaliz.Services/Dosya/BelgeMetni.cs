using System.Text;
using DocumentFormat.OpenXml.Packaging;
using UglyToad.PdfPig;

namespace SinavAnaliz.Services.Dosya;

/// <summary>
/// Soru kitapçığı belgesinden (PDF ya da Word .docx) düz metin çıkarır. Taranmış kitapçık görseli (JPG/PNG) de
/// yüklenebilir; görselden metin çıkarılmaz, yapay zekâ görseli doğrudan okur.
/// </summary>
public static class BelgeMetni
{
    public const string Pdf = "application/pdf";
    public const string Docx = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    public const string Jpeg = "image/jpeg";
    public const string Png = "image/png";

    /// <summary>Yapay zekâya dosyanın kendisi gönderilebilen türler (PDF ve görseller); Word belgesinin metni gönderilir.</summary>
    public static bool DosyaOlarakOkunur(string tur) => tur is Pdf or Jpeg or Png;

    public const string Uzantilar = ".pdf,.docx,.jpg,.jpeg,.png";

    /// <summary>Dosya adına göre tür; desteklenmiyorsa null.</summary>
    public static string? Tur(string dosyaAdi) => Path.GetExtension(dosyaAdi).ToLowerInvariant() switch
    {
        ".pdf" => Pdf,
        ".docx" => Docx,
        ".jpg" or ".jpeg" => Jpeg,
        ".png" => Png,
        _ => null
    };

    public static string? Cikar(byte[] icerik, string tur)
    {
        try
        {
            return tur == Pdf ? PdfMetni(icerik) : tur == Docx ? WordMetni(icerik) : null;
        }
        catch (Exception)
        {
            return null; // bozuk / şifreli belge: metin olmadan da saklanır, yapay zekâ PDF'i kendisi okur
        }
    }

    private static string PdfMetni(byte[] icerik)
    {
        using var belge = PdfDocument.Open(icerik);
        var s = new StringBuilder();
        foreach (var sayfa in belge.GetPages())
        {
            // Satır yapısını korumak için kelimeleri satırlara göre birleştir.
            foreach (var satir in sayfa.GetWords().GroupBy(k => Math.Round(k.BoundingBox.Bottom / 3)).OrderByDescending(g => g.Key))
                s.AppendLine(string.Join(" ", satir.OrderBy(k => k.BoundingBox.Left).Select(k => k.Text)));
            s.AppendLine();
        }
        return s.ToString();
    }

    private static string WordMetni(byte[] icerik)
    {
        using var akis = new MemoryStream(icerik);
        using var belge = WordprocessingDocument.Open(akis, false);
        var govde = belge.MainDocumentPart?.Document?.Body;
        if (govde == null) return "";
        var s = new StringBuilder();
        foreach (var p in govde.Descendants<DocumentFormat.OpenXml.Wordprocessing.Paragraph>())
            s.AppendLine(p.InnerText);
        return s.ToString();
    }
}
