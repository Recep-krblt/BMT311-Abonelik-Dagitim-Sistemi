using AbonelikSistemi.Web.Models;
using AbonelikSistemi.Web.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AbonelikSistemi.Web.Controllers;

[Authorize(Roles = "YONETICI")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class RaporController(RaporRepository raporRepo) : BaseAppController
{
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? islemTipi, int? abonelikId)
    {
        var ct = HttpContext.RequestAborted;
        var bolgeTask = raporRepo.GetBolgeDolulukRaporuAsync(q, ct);
        var paketTask = raporRepo.GetPaketBolgeDagilimRaporuAsync(q, ct);
        var logTask = raporRepo.GetAbonelikLoglariAsync(abonelikId, islemTipi, ct);
        await Task.WhenAll(bolgeTask, paketTask, logTask);

        var vm = new RaporlarViewModel
        {
            Arama = q,
            IslemTipi = islemTipi,
            LogAbonelikId = abonelikId,
            BolgeDoluluklari = bolgeTask.Result,
            PaketDagilimlari = paketTask.Result,
            Loglar = logTask.Result
        };
        return View(vm);
    }
}
