using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace LuxeWear.Web.ViewComponents;

public class BrandingViewComponent : ViewComponent
{
    private readonly ICmsService _cmsService;
    private readonly IMemoryCache _cache;

    public BrandingViewComponent(ICmsService cmsService, IMemoryCache cache)
    {
        _cmsService = cmsService;
        _cache = cache;
    }

    public async Task<IViewComponentResult> InvokeAsync(string variant = "head")
    {
        var model = await GetModelAsync();
        return variant.ToLowerInvariant() switch
        {
            "logo" or "header" => View("Logo", model),
            "footer" => View("Footer", model),
            "drawer" => View("Drawer", model),
            "name" => View("Name", model),
            _ => View("Head", model)
        };
    }

    internal async Task<BrandingModel> GetModelAsync()
    {
        return await _cache.GetOrCreateAsync(BrandingSettingsDto.CacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            var result = await _cmsService.GetWebsiteSettingsAsync();
            var dto = BrandingSettingsDto.FromSettings(result.Data ?? Array.Empty<WebsiteSettingDto>());
            return BrandingModel.FromDto(dto);
        }) ?? BrandingModel.FromDto(new BrandingSettingsDto());
    }
}

public class BrandingModel
{
    public string StoreName { get; set; } = "LuxeWear";
    public string Tagline { get; set; } = string.Empty;
    public string LogoUrl { get; set; } = string.Empty;
    public string LogoDarkUrl { get; set; } = string.Empty;
    public string SymbolUrl { get; set; } = string.Empty;
    public string FaviconUrl { get; set; } = string.Empty;
    public string AppleTouchIconUrl { get; set; } = string.Empty;
    public string HeaderDisplay { get; set; } = "text";
    public int LogoHeight { get; set; } = 36;
    public string ThemeColor { get; set; } = "#1A1A1A";
    public string BackgroundColor { get; set; } = "#F8F5F0";
    public string LogoColor { get; set; } = "#0A0A0A";
    public string BrandNameColor { get; set; } = "#0A0A0A";
    public bool ApplyLogoTint { get; set; } = true;

    /// <summary>Logo URL with symbol / default fallback so "logo only" never renders blank.</summary>
    public string EffectiveLogoUrl =>
        !string.IsNullOrWhiteSpace(LogoUrl) ? LogoUrl.Trim()
        : !string.IsNullOrWhiteSpace(LogoDarkUrl) ? LogoDarkUrl.Trim()
        : !string.IsNullOrWhiteSpace(SymbolUrl) ? SymbolUrl.Trim()
        : "/branding/defaults/vastravilla-logo-primary.svg";

    public bool ShowLogoInHeader =>
        HeaderDisplay is "logo" or "both";

    /// <summary>Show store name for text/both; fall back to text if logo mode somehow cannot render.</summary>
    public bool ShowTextInHeader =>
        HeaderDisplay is "text" or "both"
        || (HeaderDisplay == "logo" && string.IsNullOrWhiteSpace(EffectiveLogoUrl));

    public bool UseLogoTint =>
        ApplyLogoTint && !string.IsNullOrWhiteSpace(LogoColor);

    public string EffectiveFavicon => !string.IsNullOrWhiteSpace(FaviconUrl) ? FaviconUrl
        : !string.IsNullOrWhiteSpace(SymbolUrl) ? SymbolUrl : "/favicon.ico";
    public string EffectiveAppleIcon => !string.IsNullOrWhiteSpace(AppleTouchIconUrl) ? AppleTouchIconUrl
        : EffectiveFavicon;
    public bool FaviconIsSvg => EffectiveFavicon.EndsWith(".svg", StringComparison.OrdinalIgnoreCase);

    public static BrandingModel FromDto(BrandingSettingsDto dto) => new()
    {
        StoreName = dto.StoreName,
        Tagline = dto.Tagline,
        LogoUrl = dto.LogoUrl,
        LogoDarkUrl = dto.LogoDarkUrl,
        SymbolUrl = dto.SymbolUrl,
        FaviconUrl = dto.FaviconUrl,
        AppleTouchIconUrl = dto.AppleTouchIconUrl,
        HeaderDisplay = dto.HeaderDisplay,
        LogoHeight = dto.LogoHeight,
        ThemeColor = dto.ThemeColor,
        BackgroundColor = dto.BackgroundColor,
        LogoColor = dto.LogoColor,
        BrandNameColor = dto.BrandNameColor,
        ApplyLogoTint = dto.ApplyLogoTint
    };
}
