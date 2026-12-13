using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AbonelikSistemi.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace AbonelikSistemi.Web.Controllers;

public abstract class BaseAppController : Controller
{
    private static readonly EmailAddressAttribute EmailValidator = new();

    protected int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    protected IActionResult RedirectWithError(string message, string redirectAction)
    {
        TempData["Error"] = message;
        return RedirectToAction(redirectAction);
    }

    protected static bool IsValidEmail(string? email)
        => !string.IsNullOrWhiteSpace(email) && EmailValidator.IsValid(email.Trim());

    protected static bool IsValidPasswordLength(string? password)
        => password is not null && password.Length is >= 6 and <= 72;

    protected async Task<IActionResult> RunDbMutationAsync(
        Func<Task> action,
        string successMessage,
        string redirectAction,
        string? redirectController = null)
    {
        try
        {
            await action();
            TempData["Success"] = successMessage;
        }
        catch (PostgresException ex)
        {
            TempData["Error"] = PostgresErrorMapper.ToUserMessage(ex);
        }
        catch (ArgumentException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return redirectController is null
            ? RedirectToAction(redirectAction)
            : RedirectToAction(redirectAction, redirectController);
    }
}
