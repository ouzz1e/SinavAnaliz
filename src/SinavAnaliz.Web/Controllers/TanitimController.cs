using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SinavAnaliz.Web.Controllers;

/// <summary>
/// Giriş yapmadan açılan tanıtım turu (sunum için). Bilerek veritabanına bağımlılığı yoktur:
/// ekranlar gerçek arayüzün birebir benzeridir ama içindeki bütün veriler görünümde yazılı örneklerdir.
/// </summary>
[AllowAnonymous]
public class TanitimController : Controller
{
    public IActionResult Index() => View();
}
