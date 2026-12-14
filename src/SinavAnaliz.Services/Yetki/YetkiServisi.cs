using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain;
using SinavAnaliz.Domain.Entities;
using SinavAnaliz.Domain.Enums;

namespace SinavAnaliz.Services.Yetki;

/// <summary>
/// Yönetim işlemlerinde kullanıcının yetki alanı (hocanın rol tanımı):
///  - Bilgi işlem (sistem yöneticisi): dekan ve yönetici hesapları, teknik ayarlar. Akademik veriye erişmez.
///  - Dekan: fakültesindeki bölümler, bölüm başkanı atama, dönemler, optik şablon, not kuralları.
///  - Bölüm başkanı: yalnızca kendi bölümü — Bologna'dan ders aktarımı, ders–öğretim elemanı eşleştirme, öğretim elemanı hesapları.
/// </summary>
public record YonetimKapsami(int KullaniciId, bool BilgiIslem, bool Dekan, bool BolumBaskani, int? FakulteId, int? BolumId)
{
    /// <summary>Bu kullanıcının başkasına verip alabileceği roller.</summary>
    public IReadOnlyList<string> AtanabilirRoller =>
        Roller.Tumu.Where(r =>
            (BilgiIslem && r is Roller.SistemYoneticisi or Roller.Dekan) ||
            (Dekan && r is Roller.BolumBaskani or Roller.OgretimElemani) ||
            (BolumBaskani && r == Roller.OgretimElemani)).ToList();
}

/// <summary>
/// "Kim hangi dersi görebilir / değiştirebilir?" sorusunun TEK cevap yeri.
/// Controller'lar ders verisine erişmeden önce mutlaka buradan geçer.
///
///  - Öğretim elemanı  : eğitmeni olduğu ders açılışları → okuma + yazma
///  - Bölüm başkanı    : kendi bölümündeki tüm açılışlar → okuma (kendi dersleri → yazma)
///  - Dekan            : kendi fakültesindeki tüm açılışlar → okuma
///  - Sistem yöneticisi: not verisine erişmez (kullanıcı/ayar işleri yapar)
/// </summary>
public class YetkiServisi(AppDbContext db)
{
    public static int KullaniciId(ClaimsPrincipal k) =>
        int.Parse(k.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("Oturum yok."));

    public async Task<YonetimKapsami> YonetimKapsamiAsync(ClaimsPrincipal k)
    {
        var id = KullaniciId(k);
        var b = await db.Users.Where(u => u.Id == id).Select(u => new { u.BolumId, FakulteId = (int?)u.Bolum!.FakulteId }).FirstOrDefaultAsync();
        return new YonetimKapsami(id, k.IsInRole(Roller.SistemYoneticisi), k.IsInRole(Roller.Dekan), k.IsInRole(Roller.BolumBaskani),
            b?.FakulteId, b?.BolumId);
    }

    /// <summary>Kullanıcının yönetebildiği bölümler (dekan: fakültesi, bölüm başkanı: kendi bölümü, bilgi işlem: hepsi).</summary>
    public IQueryable<Bolum> YonetebildigiBolumler(YonetimKapsami k) =>
        db.Bolumler.Where(b => k.BilgiIslem || (k.Dekan && b.FakulteId == k.FakulteId) || (k.BolumBaskani && b.Id == k.BolumId));

    /// <summary>Yalnızca akademik yönetim kapsamı (bilgi işlem hariç): ders, dönem ve rapor işlemleri için.</summary>
    public IQueryable<Bolum> AkademikBolumler(YonetimKapsami k) =>
        db.Bolumler.Where(b => (k.Dekan && b.FakulteId == k.FakulteId) || (k.BolumBaskani && b.Id == k.BolumId));

    /// <summary>
    /// Yönetebildiği kullanıcılar: bilgi işlem → dekan ve yönetici hesapları; dekan → fakültesindeki bölüm başkanı ve
    /// öğretim elemanları; bölüm başkanı → bölümündeki öğretim elemanları. Üst roldeki biri alt rolden yönetilemez.
    /// </summary>
    public IQueryable<Kullanici> YonetebildigiKullanicilar(YonetimKapsami k)
    {
        var dekanlar = RolSahipleri(Roller.Dekan);
        var yoneticiler = RolSahipleri(Roller.SistemYoneticisi);
        var baskanlar = RolSahipleri(Roller.BolumBaskani);
        return db.Users.Where(u => u.Id != k.KullaniciId && (
            (k.BilgiIslem && (dekanlar.Contains(u.Id) || yoneticiler.Contains(u.Id))) ||
            (k.Dekan && u.Bolum!.FakulteId == k.FakulteId && !dekanlar.Contains(u.Id) && !yoneticiler.Contains(u.Id)) ||
            (k.BolumBaskani && u.BolumId == k.BolumId && !baskanlar.Contains(u.Id) && !dekanlar.Contains(u.Id) && !yoneticiler.Contains(u.Id))));
    }

    private IQueryable<int> RolSahipleri(string rol) =>
        db.UserRoles.Where(ur => db.Roles.Any(r => r.Id == ur.RoleId && r.Name == rol)).Select(ur => ur.UserId);

    /// <summary>Kullanıcının görebildiği ders açılışları.</summary>
    public async Task<IQueryable<DersAcilis>> GorebildigiAcilislarAsync(ClaimsPrincipal k)
    {
        var id = KullaniciId(k);
        var sorgu = db.DersAcilislari.AsQueryable();

        // Bölüm başkanı ve dekan başkasının dersini yalnızca en az bir sınav raporu bölüm başkanlığına gönderildiyse görür;
        // taslak raporlar resmî değerlendirme sayılmaz (hocanın 11. maddesi).
        if (k.IsInRole(Roller.Dekan))
        {
            var fakulteId = await db.Users.Where(u => u.Id == id).Select(u => u.Bolum!.FakulteId).FirstOrDefaultAsync();
            return sorgu.Where(a => a.Egitmenler.Any(e => e.KullaniciId == id)
                || (a.Ders.Bolum.FakulteId == fakulteId && a.Sinavlar.Any(s => s.RaporDurumu != RaporDurumu.Taslak)));
        }

        if (k.IsInRole(Roller.BolumBaskani))
        {
            var bolumId = await db.Users.Where(u => u.Id == id).Select(u => u.BolumId).FirstOrDefaultAsync();
            return sorgu.Where(a => a.Egitmenler.Any(e => e.KullaniciId == id)
                || (a.Ders.BolumId == bolumId && a.Sinavlar.Any(s => s.RaporDurumu != RaporDurumu.Taslak)));
        }

        return sorgu.Where(a => a.Egitmenler.Any(e => e.KullaniciId == id));
    }

    public async Task<bool> GorebilirMiAsync(ClaimsPrincipal k, int dersAcilisId) =>
        await (await GorebildigiAcilislarAsync(k)).AnyAsync(a => a.Id == dersAcilisId);

    /// <summary>
    /// Sınavın sonuç ve analiz raporunu görebilir mi? Dersin öğretim elemanları (yardımcı dahil) her zaman; bölüm başkanı
    /// ve dekan yalnızca rapor "Bölüm Başkanlığına Gönder" ile gönderildikten sonra.
    /// </summary>
    public async Task<bool> RaporuGorebilirMiAsync(ClaimsPrincipal k, int sinavId)
    {
        var s = await db.Sinavlar.Where(x => x.Id == sinavId).Select(x => new { x.DersAcilisId, x.RaporDurumu }).FirstOrDefaultAsync();
        if (s == null) return false;
        if (await EgitmenMiAsync(k, s.DersAcilisId)) return true;
        return s.RaporDurumu != RaporDurumu.Taslak && await GorebilirMiAsync(k, s.DersAcilisId);
    }

    /// <summary>Gönderilen raporu inceleyip revizyon isteyebilir mi? Dersin bölümünün başkanı.</summary>
    public async Task<bool> RaporuInceleyebilirMiAsync(ClaimsPrincipal k, int sinavId)
    {
        if (!k.IsInRole(Roller.BolumBaskani)) return false;
        var id = KullaniciId(k);
        var bolumId = await db.Users.Where(u => u.Id == id).Select(u => u.BolumId).FirstOrDefaultAsync();
        return await db.Sinavlar.AnyAsync(x => x.Id == sinavId && x.DersAcilis.Ders.BolumId == bolumId);
    }

    /// <summary>
    /// Yazma yetkisi yalnızca dersin eğitmenlerinde vardır (bölüm başkanı ve dekan dahil).
    /// Yardımcı öğretim elemanı da sınav, puanlama, eşleştirme ve rapor işlemlerinde aynı yetkiye sahiptir.
    /// </summary>
    public async Task<bool> DegistirebilirMiAsync(ClaimsPrincipal k, int dersAcilisId)
    {
        var id = KullaniciId(k);
        return await db.DersEgitmenleri.AnyAsync(e => e.DersAcilisId == dersAcilisId && e.KullaniciId == id && e.DersAcilis.KesinlesmeTarihi == null)
               && !await ArsivMiAsync(dersAcilisId);
    }

    /// <summary>
    /// Açılış aktif dönemden önceki bir döneme mi ait? Geçmiş dönemler kendiliğinden salt okunurdur
    /// (kesinleştirilmemiş olsalar da); aktif ve gelecek dönemler yazılabilir.
    /// </summary>
    public async Task<bool> ArsivMiAsync(int dersAcilisId)
    {
        if (await db.DersAcilislari.AnyAsync(a => a.Id == dersAcilisId && a.Donem.KapanisTarihi != null)) return true;
        var aktif = await db.Donemler.Where(d => d.Aktif).Select(d => new { d.AkademikYil, d.Yariyil }).FirstOrDefaultAsync();
        if (aktif == null) return false;
        return await db.DersAcilislari.AnyAsync(a => a.Id == dersAcilisId
            && (string.Compare(a.Donem.AkademikYil, aktif.AkademikYil) < 0
                || (a.Donem.AkademikYil == aktif.AkademikYil && a.Donem.Yariyil < aktif.Yariyil)));
    }

    /// <summary>Dersin eğitmeni mi (kesinleşmeden bağımsız)? Kesinleşmiş derste OBİS dosyası almak ve kesinleştirmek için.</summary>
    public Task<bool> EgitmenMiAsync(ClaimsPrincipal k, int dersAcilisId)
    {
        var id = KullaniciId(k);
        return db.DersEgitmenleri.AnyAsync(e => e.DersAcilisId == dersAcilisId && e.KullaniciId == id);
    }

    /// <summary>Kesinleşmiş dersin kilidini açabilir mi? Dersin bölümünün başkanı.</summary>
    public async Task<bool> KilitAcabilirMiAsync(ClaimsPrincipal k, int dersAcilisId)
    {
        if (!k.IsInRole(Roller.BolumBaskani)) return false;
        var id = KullaniciId(k);
        var bolumId = await db.Users.Where(u => u.Id == id).Select(u => u.BolumId).FirstOrDefaultAsync();
        return await db.DersAcilislari.AnyAsync(a => a.Id == dersAcilisId && a.Ders.BolumId == bolumId);
    }

    /// <summary>Dersin sorumlu öğretim elemanı mı? (Yardımcı atayıp kaldırabilen tek kişi.)</summary>
    public Task<bool> SorumluMuAsync(ClaimsPrincipal k, int dersAcilisId)
    {
        var id = KullaniciId(k);
        return db.DersEgitmenleri.AnyAsync(e => e.DersAcilisId == dersAcilisId && e.KullaniciId == id && !e.Yardimci);
    }
}
