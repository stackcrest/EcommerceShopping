using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using LuxeWear.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class BrandingController : Controller
{
    private readonly ICmsService _cmsService;
    private readonly IFileStorageService _fileStorage;
    private readonly IMemoryCache _cache;

    public BrandingController(ICmsService cmsService, IFileStorageService fileStorage, IMemoryCache cache)
    {
        _cmsService = cmsService;
        _fileStorage = fileStorage;
        _cache = cache;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = await LoadAsync(cancellationToken);
        return View("~/Areas/SuperAdmin/Views/Branding/Index.cshtml", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(
        BrandingSettingsDto model,
        IFormFile? logoFile,
        IFormFile? logoDarkFile,
        IFormFile? symbolFile,
        IFormFile? faviconFile,
        IFormFile? appleTouchIconFile,
        string? logoSvgCode,
        string? logoDarkSvgCode,
        string? symbolSvgCode,
        string? faviconSvgCode,
        CancellationToken cancellationToken)
    {
        if (model is null)
        {
            TempData["Error"] = "Invalid branding settings.";
            return RedirectToAction(nameof(Index));
        }

        var existing = await LoadAsync(cancellationToken);

        model.StoreName = string.IsNullOrWhiteSpace(model.StoreName) ? "LuxeWear" : model.StoreName.Trim();
        model.Tagline = model.Tagline?.Trim() ?? string.Empty;
        model.HeaderDisplay = NormalizeHeaderDisplay(model.HeaderDisplay);
        model.LogoHeight = model.LogoHeight is > 0 and <= 120 ? model.LogoHeight : 36;
        model.ThemeColor = NormalizeHex(model.ThemeColor, "#1A1A1A");
        model.BackgroundColor = NormalizeHex(model.BackgroundColor, "#F8F5F0");
        model.LogoColor = NormalizeHex(model.LogoColor, "#0A0A0A");
        model.BrandNameColor = NormalizeHex(model.BrandNameColor, "#0A0A0A");
        model.LogoUrl = model.LogoUrl?.Trim() ?? string.Empty;
        model.LogoDarkUrl = model.LogoDarkUrl?.Trim() ?? string.Empty;
        model.SymbolUrl = model.SymbolUrl?.Trim() ?? string.Empty;
        model.FaviconUrl = model.FaviconUrl?.Trim() ?? string.Empty;
        model.AppleTouchIconUrl = model.AppleTouchIconUrl?.Trim() ?? existing.AppleTouchIconUrl;

        if (!await ApplyAssetAsync(
                logoSvgCode, logoFile, model.LogoUrl, url => model.LogoUrl = url ?? "",
                nameof(model.LogoUrl), cancellationToken))
            return View("~/Areas/SuperAdmin/Views/Branding/Index.cshtml", await LoadAsync(cancellationToken));

        if (!await ApplyAssetAsync(
                logoDarkSvgCode, logoDarkFile, model.LogoDarkUrl, url => model.LogoDarkUrl = url ?? "",
                nameof(model.LogoDarkUrl), cancellationToken))
            return View("~/Areas/SuperAdmin/Views/Branding/Index.cshtml", await LoadAsync(cancellationToken));

        if (!await ApplyAssetAsync(
                symbolSvgCode, symbolFile, model.SymbolUrl, url => model.SymbolUrl = url ?? "",
                nameof(model.SymbolUrl), cancellationToken))
            return View("~/Areas/SuperAdmin/Views/Branding/Index.cshtml", await LoadAsync(cancellationToken));

        if (!await ApplyAssetAsync(
                faviconSvgCode, faviconFile, model.FaviconUrl, url => model.FaviconUrl = url ?? "",
                nameof(model.FaviconUrl), cancellationToken))
            return View("~/Areas/SuperAdmin/Views/Branding/Index.cshtml", await LoadAsync(cancellationToken));

        var apple = await BrandingMediaHelper.TryUploadAsync(
            appleTouchIconFile, _fileStorage, model.AppleTouchIconUrl, cancellationToken);
        if (!apple.Success)
        {
            ModelState.AddModelError(nameof(model.AppleTouchIconUrl), apple.Error ?? "Upload failed.");
            TempData["Error"] = apple.Error;
            return View("~/Areas/SuperAdmin/Views/Branding/Index.cshtml", await LoadAsync(cancellationToken));
        }
        model.AppleTouchIconUrl = apple.Url ?? model.AppleTouchIconUrl;

        if ((model.HeaderDisplay is "logo" or "both") && string.IsNullOrWhiteSpace(model.LogoUrl))
        {
            TempData["Error"] = "Upload or paste a logo SVG when header display includes the logo.";
            return View("~/Areas/SuperAdmin/Views/Branding/Index.cshtml", await LoadAsync(cancellationToken));
        }

        var result = await _cmsService.UpdateWebsiteSettingsAsync(model.ToSyncedSettings(), cancellationToken);
        if (result.Success)
            InvalidateCaches();

        TempData[result.Success ? "Success" : "Error"] =
            result.Success ? "Branding saved. Refresh the storefront to see changes." : result.Message ?? "Unable to save branding.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetDefaults(CancellationToken cancellationToken)
    {
        var defaults = new BrandingSettingsDto
        {
            StoreName = "वस्त्रvilla",
            Tagline = "Fashion that flows with you",
            LogoUrl = "/branding/defaults/vastravilla-logo-primary.svg",
            LogoDarkUrl = "/branding/defaults/vastravilla-logo-primary.svg",
            SymbolUrl = "/branding/defaults/vastravilla-symbol.svg",
            FaviconUrl = "/branding/defaults/vastravilla-favicon.svg",
            AppleTouchIconUrl = "/branding/defaults/vastravilla-logo-stacked.svg",
            HeaderDisplay = "both",
            LogoHeight = 36,
            ThemeColor = "#0A0A0A",
            BackgroundColor = "#F5F0E8",
            LogoColor = "#0A0A0A",
            BrandNameColor = "#0A0A0A",
            ApplyLogoTint = true
        };

        var result = await _cmsService.UpdateWebsiteSettingsAsync(defaults.ToSyncedSettings(), cancellationToken);
        if (result.Success)
            InvalidateCaches();

        TempData[result.Success ? "Success" : "Error"] =
            result.Success ? "Branding reset to Vastravilla defaults." : result.Message ?? "Unable to reset branding.";

        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> ApplyAssetAsync(
        string? svgCode,
        IFormFile? file,
        string? currentUrl,
        Action<string?> setUrl,
        string fieldName,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(svgCode))
        {
            var svg = await BrandingMediaHelper.TrySaveSvgCodeAsync(svgCode, _fileStorage, currentUrl, cancellationToken);
            if (!svg.Success)
            {
                ModelState.AddModelError(fieldName, svg.Error ?? "Invalid SVG.");
                TempData["Error"] = svg.Error;
                return false;
            }
            setUrl(svg.Url);
            return true;
        }

        if (file is not null && file.Length > 0)
        {
            var upload = await BrandingMediaHelper.TryUploadAsync(file, _fileStorage, currentUrl, cancellationToken);
            if (!upload.Success)
            {
                ModelState.AddModelError(fieldName, upload.Error ?? "Upload failed.");
                TempData["Error"] = upload.Error;
                return false;
            }
            setUrl(upload.Url);
        }

        return true;
    }

    private async Task<BrandingSettingsDto> LoadAsync(CancellationToken cancellationToken)
    {
        var settings = await _cmsService.GetWebsiteSettingsAsync(cancellationToken);
        var all = settings.Data ?? Array.Empty<WebsiteSettingDto>();
        var existingKeys = all
            .Where(s => string.Equals(s.Group, BrandingSettingsDto.GroupName, StringComparison.OrdinalIgnoreCase)
                        || s.Key.StartsWith("Branding", StringComparison.OrdinalIgnoreCase))
            .Select(s => s.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var missing = BrandingSettingsDto.Definitions
            .Where(d => !existingKeys.Contains(d.Key))
            .Select(d => new WebsiteSettingDto
            {
                Key = d.Key,
                Value = d.DefaultValue,
                Group = BrandingSettingsDto.GroupName,
                Description = d.Description
            })
            .ToList();

        if (missing.Count > 0)
            await _cmsService.UpdateWebsiteSettingsAsync(missing, cancellationToken);

        settings = await _cmsService.GetWebsiteSettingsAsync(cancellationToken);
        return BrandingSettingsDto.FromSettings(settings.Data ?? Array.Empty<WebsiteSettingDto>());
    }

    private void InvalidateCaches()
    {
        _cache.Remove(BrandingSettingsDto.CacheKey);
        _cache.Remove("lw:seo-settings");
    }

    private static string NormalizeHeaderDisplay(string? value)
    {
        var v = (value ?? "text").Trim().ToLowerInvariant();
        return v is "logo" or "both" ? v : "text";
    }

    private static string NormalizeHex(string? value, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
            return fallback;

        value = value.Trim();
        if (!value.StartsWith('#'))
            value = "#" + value;

        return value.Length is >= 4 and <= 9 ? value : fallback;
    }
}
