using Microsoft.EntityFrameworkCore;
using SinavAnaliz.Data;
using SinavAnaliz.Domain.Entities;

namespace SinavAnaliz.Web.Altyapi;

/// <summary>
/// Kullanıcının üst çubuktan seçtiği dönemi çerezde tutar. Seçim yoksa aktif dönem kullanılır.
/// Geçmiş dönemler bu sayede arşiv olarak görüntülenebilir.
/// </summary>
public class DonemBaglami(AppDbContext db, IHttpContextAccessor http)
{
    public const string CerezAdi = "SinavAnaliz.Donem";
    private Donem? _secili;

    public async Task<Donem?> SeciliDonemAsync()
    {
        if (_secili != null) return _secili;

        if (int.TryParse(http.HttpContext?.Request.Cookies[CerezAdi], out var id))
            _secili = await db.Donemler.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);

        _secili ??= await db.Donemler.AsNoTracking().FirstOrDefaultAsync(d => d.Aktif)
                    ?? await db.Donemler.AsNoTracking().OrderByDescending(d => d.AkademikYil).ThenByDescending(d => d.Yariyil).FirstOrDefaultAsync();
        return _secili;
    }

    public Task<List<Donem>> TumDonemlerAsync() =>
        db.Donemler.AsNoTracking().OrderByDescending(d => d.AkademikYil).ThenByDescending(d => d.Yariyil).ToListAsync();

    public void Sec(int donemId) =>
        http.HttpContext!.Response.Cookies.Append(CerezAdi, donemId.ToString(),
            new CookieOptions { HttpOnly = true, IsEssential = true, SameSite = SameSiteMode.Lax, Expires = DateTimeOffset.Now.AddDays(180) });
}
