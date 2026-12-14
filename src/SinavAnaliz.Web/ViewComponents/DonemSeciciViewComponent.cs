using Microsoft.AspNetCore.Mvc;
using SinavAnaliz.Web.Altyapi;

namespace SinavAnaliz.Web.ViewComponents;

/// <summary>Üst çubuktaki dönem seçim kutusu.</summary>
public class DonemSeciciViewComponent(DonemBaglami donemBaglami) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        ViewBag.Secili = await donemBaglami.SeciliDonemAsync();
        return View(await donemBaglami.TumDonemlerAsync());
    }
}
