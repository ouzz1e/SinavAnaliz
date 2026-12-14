using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SinavAnaliz.Domain;
using SinavAnaliz.Services;
using SinavAnaliz.Services.Yetki;

namespace SinavAnaliz.Web.Areas.Yonetim.Controllers;

/// <summary>
/// Yönetim alanındaki controller'ların ortak tabanı. Dekan, bölüm başkanı ve bilgi işlem (sistem yöneticisi) girebilir;
/// her controller ayrıca kendi rolünü ister ve veriyi <see cref="YonetimKapsami"/> ile süzer. Ekranın gizlenmesi yetki
/// sayılmaz: her işlem sunucuda yeniden kontrol edilir.
/// </summary>
[Area("Yonetim")]
[Authorize(Roles = Roller.SistemYoneticisi + "," + Roller.Dekan + "," + Roller.BolumBaskani)]
public abstract class YonetimController : Controller
{
    private YonetimKapsami? kapsam;

    protected async Task<YonetimKapsami> KapsamAsync() =>
        kapsam ??= await HttpContext.RequestServices.GetRequiredService<YetkiServisi>().YonetimKapsamiAsync(User);

    /// <summary>Servis sonucunu bir sonraki sayfada gösterilecek bildirime çevirir.</summary>
    protected void Bildir(IslemSonucu sonuc) =>
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
}
