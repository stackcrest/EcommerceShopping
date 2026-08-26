using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace LuxeWear.Web.Controllers;

public class ManifestController : Controller
{
    private readonly ICmsService _cmsService;
    private readonly IMemoryCache _cache;

    public ManifestController(ICmsService cmsService, IMemoryCache cache)
    {
        _cmsService = cmsService;
        _cache = cache;
    }

    [HttpGet("/site.webmanifest")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> WebManifest(CancellationToken cancellationToken)
    {
        var branding = await _cache.GetOrCreateAsync(BrandingSettingsDto.CacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            var result = await _cmsService.GetWebsiteSettingsAsync(cancellationToken);
            return BrandingSettingsDto.FromSettings(result.Data ?? Array.Empty<WebsiteSettingDto>());
        }) ?? new BrandingSettingsDto();

        var icon = !string.IsNullOrWhiteSpace(branding.FaviconUrl) ? branding.FaviconUrl
            : !string.IsNullOrWhiteSpace(branding.SymbolUrl) ? branding.SymbolUrl
            : "/favicon.ico";

        var manifest = new
        {
            name = branding.StoreName,
            short_name = branding.StoreName.Length > 12 ? branding.StoreName[..12] : branding.StoreName,
            description = branding.Tagline,
            start_url = "/",
            display = "standalone",
            background_color = branding.BackgroundColor,
            theme_color = branding.ThemeColor,
            icons = new[]
            {
                new
                {
                    src = icon,
                    sizes = icon.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) ? "any" : "192x192",
                    type = icon.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) ? "image/svg+xml" : "image/png"
                }
            }
        };

        return Json(manifest);
    }
}
