using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class SeoController : Controller
{
    private readonly ICmsService _cmsService;
    private readonly IMemoryCache _cache;

    public SeoController(ICmsService cmsService, IMemoryCache cache)
    {
        _cmsService = cmsService;
        _cache = cache;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = await LoadAsync(cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(SeoSettingsDto model, CancellationToken cancellationToken)
    {
        if (model is null)
        {
            TempData["Error"] = "Invalid SEO settings.";
            return RedirectToAction(nameof(Index));
        }

        model.SiteName = model.SiteName?.Trim() ?? "LuxeWear";
        model.DefaultTitle = string.IsNullOrWhiteSpace(model.DefaultTitle) ? model.SiteName : model.DefaultTitle.Trim();
        model.DefaultDescription = model.DefaultDescription?.Trim() ?? string.Empty;
        model.CanonicalBaseUrl = NormalizeBaseUrl(model.CanonicalBaseUrl);

        if (model.NoIndexStorefront)
            model.RobotsDefault = "noindex,nofollow";
        else if (string.IsNullOrWhiteSpace(model.RobotsDefault))
            model.RobotsDefault = "index,follow";

        var result = await _cmsService.UpdateWebsiteSettingsAsync(model.ToSettings(), cancellationToken);
        if (result.Success)
            _cache.Remove("lw:seo-settings");
        TempData[result.Success ? "Success" : "Error"] =
            result.Success ? "SEO settings saved." : result.Message ?? "Unable to save SEO settings.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetDefaults(CancellationToken cancellationToken)
    {
        var defaults = new SeoSettingsDto();
        var result = await _cmsService.UpdateWebsiteSettingsAsync(defaults.ToSettings(), cancellationToken);
        if (result.Success)
            _cache.Remove("lw:seo-settings");
        TempData[result.Success ? "Success" : "Error"] =
            result.Success ? "SEO settings reset to defaults." : result.Message ?? "Unable to reset SEO settings.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<SeoSettingsDto> LoadAsync(CancellationToken cancellationToken)
    {
        var settings = await _cmsService.GetWebsiteSettingsAsync(cancellationToken);
        var all = settings.Data ?? Array.Empty<WebsiteSettingDto>();
        var existingKeys = all
            .Where(s => string.Equals(s.Group, SeoSettingsDto.GroupName, StringComparison.OrdinalIgnoreCase)
                        || s.Key.StartsWith("Seo", StringComparison.OrdinalIgnoreCase))
            .Select(s => s.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var missing = SeoSettingsDto.Definitions
            .Where(d => !existingKeys.Contains(d.Key))
            .Select(d => new WebsiteSettingDto
            {
                Key = d.Key,
                Value = d.DefaultValue,
                Group = SeoSettingsDto.GroupName,
                Description = d.Description
            })
            .ToList();

        if (missing.Count > 0)
            await _cmsService.UpdateWebsiteSettingsAsync(missing, cancellationToken);

        settings = await _cmsService.GetWebsiteSettingsAsync(cancellationToken);
        return SeoSettingsDto.FromSettings(settings.Data ?? Array.Empty<WebsiteSettingDto>());
    }

    private static string NormalizeBaseUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return string.Empty;

        url = url.Trim().TrimEnd('/');
        if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            url = "https://" + url;

        return url;
    }
}
