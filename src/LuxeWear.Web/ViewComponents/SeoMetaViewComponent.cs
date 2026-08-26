using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace LuxeWear.Web.ViewComponents;

public class SeoMetaViewComponent : ViewComponent
{
    private readonly ICmsService _cmsService;
    private readonly IMemoryCache _cache;

    public SeoMetaViewComponent(ICmsService cmsService, IMemoryCache cache)
    {
        _cmsService = cmsService;
        _cache = cache;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var settings = await _cache.GetOrCreateAsync("lw:seo-settings", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            var result = await _cmsService.GetWebsiteSettingsAsync();
            return SeoSettingsDto.FromSettings(result.Data ?? Array.Empty<WebsiteSettingDto>());
        }) ?? new SeoSettingsDto();

        var pageTitle = ViewContext.ViewData["Title"] as string;
        var pageDescription = ViewContext.ViewData["MetaDescription"] as string;
        var pageKeywords = ViewContext.ViewData["MetaKeywords"] as string;
        var pageImage = ViewContext.ViewData["OgImage"] as string;
        var pageType = ViewContext.ViewData["OgType"] as string;
        var canonicalPath = ViewContext.ViewData["CanonicalPath"] as string
            ?? $"{ViewContext.HttpContext.Request.Path}{ViewContext.HttpContext.Request.QueryString}";

        var separator = string.IsNullOrWhiteSpace(settings.TitleSeparator) ? "—" : settings.TitleSeparator;
        var siteName = string.IsNullOrWhiteSpace(settings.SiteName) ? "LuxeWear" : settings.SiteName;
        var titleCore = string.IsNullOrWhiteSpace(pageTitle)
            ? (string.IsNullOrWhiteSpace(settings.DefaultTitle) ? siteName : settings.DefaultTitle)
            : pageTitle!;
        var fullTitle = string.Equals(titleCore, siteName, StringComparison.OrdinalIgnoreCase)
            ? titleCore
            : $"{titleCore} {separator} {siteName}";

        var description = string.IsNullOrWhiteSpace(pageDescription)
            ? settings.DefaultDescription
            : pageDescription!;
        var keywords = string.IsNullOrWhiteSpace(pageKeywords)
            ? settings.DefaultKeywords
            : pageKeywords!;
        var robots = settings.NoIndexStorefront
            ? "noindex,nofollow"
            : (string.IsNullOrWhiteSpace(settings.RobotsDefault) ? "index,follow" : settings.RobotsDefault);

        string? canonical = null;
        if (!string.IsNullOrWhiteSpace(settings.CanonicalBaseUrl))
        {
            var path = string.IsNullOrWhiteSpace(canonicalPath) ? "/" : canonicalPath;
            if (!path.StartsWith('/')) path = "/" + path;
            canonical = settings.CanonicalBaseUrl.TrimEnd('/') + path;
        }

        var model = new SeoMetaModel
        {
            Title = fullTitle,
            Description = description,
            Keywords = keywords,
            Robots = robots,
            CanonicalUrl = canonical,
            OgType = string.IsNullOrWhiteSpace(pageType) ? settings.OgType : pageType!,
            OgSiteName = string.IsNullOrWhiteSpace(settings.OgSiteName) ? siteName : settings.OgSiteName,
            OgImage = string.IsNullOrWhiteSpace(pageImage) ? settings.OgImage : pageImage!,
            TwitterCard = settings.TwitterCard,
            TwitterHandle = settings.TwitterHandle,
            GoogleSiteVerification = settings.GoogleSiteVerification,
            BingSiteVerification = settings.BingSiteVerification,
            GoogleAnalyticsId = settings.GoogleAnalyticsId,
            FacebookPixelId = settings.FacebookPixelId
        };

        return View(model);
    }
}

public class SeoMetaModel
{
    public string Title { get; set; } = "LuxeWear";
    public string Description { get; set; } = string.Empty;
    public string Keywords { get; set; } = string.Empty;
    public string Robots { get; set; } = "index,follow";
    public string? CanonicalUrl { get; set; }
    public string OgType { get; set; } = "website";
    public string OgSiteName { get; set; } = "LuxeWear";
    public string OgImage { get; set; } = string.Empty;
    public string TwitterCard { get; set; } = "summary_large_image";
    public string TwitterHandle { get; set; } = string.Empty;
    public string GoogleSiteVerification { get; set; } = string.Empty;
    public string BingSiteVerification { get; set; } = string.Empty;
    public string GoogleAnalyticsId { get; set; } = string.Empty;
    public string FacebookPixelId { get; set; } = string.Empty;
}
