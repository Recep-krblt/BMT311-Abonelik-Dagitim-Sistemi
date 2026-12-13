using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace AbonelikSistemi.Web.Controllers;

public sealed class HomeController : Controller
{
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return User.FindFirstValue(ClaimTypes.Role) == "YONETICI"
                ? RedirectToAction("Index", "Admin")
                : RedirectToAction("Index", "Abone");
        }

        return RedirectToAction("Login", "Account");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();
}
