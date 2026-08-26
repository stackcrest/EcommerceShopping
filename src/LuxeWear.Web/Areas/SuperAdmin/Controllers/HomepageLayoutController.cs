using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class HomepageLayoutController : Controller
{
    private readonly ICmsService _cmsService;
    private readonly IMemoryCache _cache;

    public HomepageLayoutController(ICmsService cmsService, IMemoryCache cache)
    {
        _cmsService = cmsService;
        _cache = cache;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var result = await _cmsService.GetHomePageLayoutAsync(cancellationToken);
        var model = result.Data ?? HomePageLayoutConfig.CreateDefault();
        ViewBag.ConfigJson = HomePageLayoutConfig.Serialize(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestFormLimits(ValueCountLimit = 8192, ValueLengthLimit = 1024 * 1024)]
    [RequestSizeLimit(2 * 1024 * 1024)]
    public async Task<IActionResult> Index(HomePageLayoutConfig model, string? configJson, CancellationToken cancellationToken)
    {
        // Prefer explicit JSON payload (built by admin page JS). Fall back to bound form model.
        HomePageLayoutConfig? config = null;
        if (!string.IsNullOrWhiteSpace(configJson)
            && HomePageLayoutConfig.TryDeserialize(configJson, out var fromJson))
            config = fromJson;

        if (config is null || config.Sections.Count == 0)
            config = model is { Sections.Count: > 0 } ? HomePageLayoutConfig.Normalize(model) : null;

        if (config is null || config.Sections.Count == 0)
        {
            TempData["Error"] = "Nothing was saved — section data did not post. Use Advanced JSON or try again.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _cmsService.SaveHomePageLayoutAsync(config, cancellationToken);
        _cache.Remove(HomePageLayoutConfig.CacheKey);

        if (result.Success)
        {
            var visible = config.VisibleSections().Count();
            TempData["Success"] =
                $"Homepage layout saved ({config.Sections.Count} sections, {visible} visible). Hard-refresh the storefront (Ctrl+F5).";
        }
        else
        {
            TempData["Error"] = result.Message ?? "Unable to save homepage layout.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestFormLimits(ValueCountLimit = 8192, ValueLengthLimit = 1024 * 1024)]
    [RequestSizeLimit(2 * 1024 * 1024)]
    public async Task<IActionResult> SaveJson(string configJson, CancellationToken cancellationToken)
    {
        if (!HomePageLayoutConfig.TryDeserialize(configJson, out var config))
        {
            TempData["Error"] = "JSON was invalid or contained no sections.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _cmsService.SaveHomePageLayoutAsync(config, cancellationToken);
        _cache.Remove(HomePageLayoutConfig.CacheKey);
        TempData[result.Success ? "Success" : "Error"] =
            result.Success
                ? $"Homepage layout JSON saved ({config.Sections.Count} sections). Hard-refresh the storefront (Ctrl+F5)."
                : result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetDefaults(CancellationToken cancellationToken)
    {
        var result = await _cmsService.SaveHomePageLayoutAsync(HomePageLayoutConfig.CreateDefault(), cancellationToken);
        _cache.Remove(HomePageLayoutConfig.CacheKey);
        TempData[result.Success ? "Success" : "Error"] =
            result.Success ? "Homepage layout reset to defaults." : result.Message;
        return RedirectToAction(nameof(Index));
    }
}
