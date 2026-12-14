using Microsoft.AspNetCore.Mvc;
using SinavAnaliz.Services.Yetki;

namespace SinavAnaliz.Web.Controllers;

/// <summary>İşlem kayıtları: her kullanıcı yetki hiyerarşisine göre görebildiği kayıtları süzer ve Excel olarak indirir.</summary>
public class IslemKayitlariController(IslemKaydiSorgusu sorgu) : Controller
{
    public async Task<IActionResult> Index(IslemKaydiFiltresi filtre)
    {
        ViewBag.Turler = await sorgu.IslemTurleriAsync(User);
        ViewBag.Filtre = filtre;
        return View(await sorgu.ListeleAsync(User, filtre));
    }

    public async Task<IActionResult> Indir(IslemKaydiFiltresi filtre)
    {
        var satirlar = await sorgu.ListeleAsync(User, filtre, 20000);
        return File(IslemKaydiSorgusu.Excel(satirlar), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"islem-kayitlari-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }
}
