using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Controllers;

public class PageController : Controller
{
    private readonly ICmsService _cmsService;

    public PageController(ICmsService cmsService)
    {
        _cmsService = cmsService;
    }

    [Route("page/{slug}")]
    public async Task<IActionResult> Index(string slug, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return NotFound();

        var result = await _cmsService.GetPageBySlugAsync(slug, cancellationToken);
        if (!result.Success || result.Data is null)
            return NotFound();

        return View(result.Data);
    }
}
