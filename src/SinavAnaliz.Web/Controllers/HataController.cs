using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SinavAnaliz.Web.Controllers;

[AllowAnonymous]
[Route("Hata")]
public class HataController : Controller
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Index() => View("~/Views/Shared/Error.cshtml", Activity.Current?.Id ?? HttpContext.TraceIdentifier);
}
