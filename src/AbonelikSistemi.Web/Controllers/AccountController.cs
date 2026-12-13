using System.Security.Claims;
using AbonelikSistemi.Web.Data;
using AbonelikSistemi.Web.Models;
using AbonelikSistemi.Web.Repositories;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace AbonelikSistemi.Web.Controllers;

public sealed class AccountController(KullaniciRepository kullaniciRepo) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectByRole();
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var user = await kullaniciRepo.ValidateLoginAsync(model.Eposta, model.Sifre);
            if (user is null)
            {
                ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı, ya da hesabınız pasif durumda.");
                return View(model);
            }

            await SignInUserAsync(user);

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            return RedirectByRole(user.RolAdi);
        }
        catch (PostgresException ex)
        {
            ModelState.AddModelError(string.Empty, PostgresErrorMapper.ToUserMessage(ex));
            return View(model);
        }
    }

    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectByRole();
        }

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var newId = await kullaniciRepo.RegisterAboneAsync(
                model.Ad, model.Soyad, model.Eposta, model.Sifre, model.Telefon);
            var user = await kullaniciRepo.GetByIdAsync(newId);
            if (user is not null)
            {
                await SignInUserAsync(user);
                TempData["Success"] = "Kaydınız başarıyla oluşturuldu. Şimdi adres ekleyip abonelik talebi açabilirsiniz.";
                return RedirectToAction("Index", "Abone");
            }

            TempData["Success"] = "Kaydınız oluşturuldu. Giriş yapabilirsiniz.";
            return RedirectToAction(nameof(Login));
        }
        catch (PostgresException ex)
        {
            ModelState.AddModelError(string.Empty, PostgresErrorMapper.ToUserMessage(ex));
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    private async Task SignInUserAsync(Kullanici user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.KullaniciId.ToString()),
            new(ClaimTypes.Name, user.AdSoyad),
            new(ClaimTypes.Email, user.Eposta),
            new(ClaimTypes.Role, user.RolAdi)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
    }

    private IActionResult RedirectByRole(string? role = null)
    {
        var r = role ?? User.FindFirstValue(ClaimTypes.Role);
        return r == "YONETICI"
            ? RedirectToAction("Index", "Admin")
            : RedirectToAction("Index", "Abone");
    }
}
