using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SinavAnaliz.Web.Controllers;

namespace SinavAnaliz.Web.Altyapi;

/// <summary>İlk girişte (veya yönetici şifre verdiğinde) kullanıcı şifresini değiştirmeden başka sayfaya geçemez.</summary>
public class SifreDegistirmeZorunluFiltresi : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        var kullanici = context.HttpContext.User;
        if (kullanici.Identity?.IsAuthenticated != true) return;
        if (!kullanici.HasClaim(c => c.Type == OzelClaimler.SifreDegistirmeli)) return;
        if (context.Controller is HesapController) return;

        context.Result = new RedirectToActionResult(nameof(HesapController.SifreDegistir), "Hesap", null);
    }

    public void OnActionExecuted(ActionExecutedContext context) { }
}
