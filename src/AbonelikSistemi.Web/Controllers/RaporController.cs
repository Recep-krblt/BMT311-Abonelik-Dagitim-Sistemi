using AbonelikSistemi.Web.Models;
using AbonelikSistemi.Web.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AbonelikSistemi.Web.Controllers;

[Authorize(Roles = "YONETICI")]
public sealed class RaporController(RaporRepository raporRepo) : BaseAppController
{
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? islemTipi, int? abonelikId)
    {
        var vm = new RaporlarViewModel
        {
            Arama = q,
            IslemTipi = islemTipi,
            LogAbonelikId = abonelikId,
            BolgeDoluluklari = await raporRepo.GetBolgeDolulukRaporuAsync(q),
            PaketDagilimlari = await raporRepo.GetPaketBolgeDagilimRaporuAsync(q),
            Loglar = await raporRepo.GetAbonelikLoglariAsync(abonelikId, islemTipi)
        };
        return View(vm);
    }
}
