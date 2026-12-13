using System.Security.Claims;
using AbonelikSistemi.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace AbonelikSistemi.Web.Controllers;

public abstract class BaseAppController : Controller
{
    protected int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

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
