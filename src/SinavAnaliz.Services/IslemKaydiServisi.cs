using System.Text.RegularExpressions;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;

namespace SinavAnaliz.Services;

/// <summary>
/// Önemli işlemleri denetim için kaydeder: yapan kullanıcı (yardımcı öğretim elemanı da kendi kimliğiyle), işlem türü,
/// ilgili ders, tarih ve gerektiğinde eski/yeni değer. Ders verilmezse ayrıntıdaki "Açılış #N" / "Sınav #N" ifadesinden bulunur.
/// </summary>
public partial class IslemKaydiServisi(AppDbContext db)
{
    /// <summary>Kaydı bağlama ekler; çağıranın SaveChanges'i ile birlikte yazılır.</summary>
    public void Ekle(int? kullaniciId, string islem, string? detay = null, int? dersAcilisId = null, string? eski = null, string? yeni = null) =>
        db.IslemKayitlari.Add(new IslemKaydi
        {
            KullaniciId = kullaniciId,
            Islem = islem,
            Detay = detay,
            DersAcilisId = dersAcilisId ?? DersiBul(detay),
            EskiDeger = Kisalt(eski),
            YeniDeger = Kisalt(yeni)
        });

    private int? DersiBul(string? detay)
    {
        if (detay == null) return null;
        if (AcilisKalibi().Match(detay) is { Success: true } a) return int.Parse(a.Groups[1].Value);
        if (SinavKalibi().Match(detay) is { Success: true } s)
        {
            var sinavId = int.Parse(s.Groups[1].Value);
            return db.Sinavlar.Local.FirstOrDefault(x => x.Id == sinavId)?.DersAcilisId
                   ?? db.Sinavlar.Where(x => x.Id == sinavId).Select(x => (int?)x.DersAcilisId).FirstOrDefault();
        }
        return null;
    }

    private static string? Kisalt(string? s) => s is { Length: > 2000 } ? s[..2000] : s;

    [GeneratedRegex(@"[Aa]çılış #(\d+)")]
    private static partial Regex AcilisKalibi();

    [GeneratedRegex(@"Sınav #(\d+)")]
    private static partial Regex SinavKalibi();
}
