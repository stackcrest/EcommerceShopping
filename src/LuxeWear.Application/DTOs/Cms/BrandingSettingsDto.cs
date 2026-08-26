namespace LuxeWear.Application.DTOs.Cms;

/// <summary>
/// Typed SuperAdmin branding settings backed by WebsiteSetting Group = "Branding".
/// StoreName / Tagline also sync to Group = "General" for legacy consumers.
/// </summary>
public class BrandingSettingsDto
{
    public const string GroupName = "Branding";
    public const string CacheKey = "lw:branding-settings";

    public string StoreName { get; set; } = "वस्त्रvilla";
    public string Tagline { get; set; } = "Fashion that flows with you";
    public string LogoUrl { get; set; } = "";
    public string LogoDarkUrl { get; set; } = "";
    public string SymbolUrl { get; set; } = "";
    public string FaviconUrl { get; set; } = "";
    public string AppleTouchIconUrl { get; set; } = "";
    /// <summary>text | logo | both</summary>
    public string HeaderDisplay { get; set; } = "text";
    public int LogoHeight { get; set; } = 36;
    public string ThemeColor { get; set; } = "#1A1A1A";
    public string BackgroundColor { get; set; } = "#F8F5F0";
    /// <summary>Tint color applied to monochrome / maskable logos in the header.</summary>
    public string LogoColor { get; set; } = "#0A0A0A";
    /// <summary>Text color for the brand / store name in header and footer.</summary>
    public string BrandNameColor { get; set; } = "#0A0A0A";
    /// <summary>When true, logo is recolored with LogoColor (best for SVG / flat marks).</summary>
    public bool ApplyLogoTint { get; set; } = true;

    public static IReadOnlyList<(string Key, string DefaultValue, string Description)> Definitions { get; } =
    [
        ("BrandingStoreName", "वस्त्रvilla", "Primary brand / store name shown in header and footer"),
        ("BrandingTagline", "Fashion that flows with you", "Short tagline under the brand in footer"),
        ("BrandingLogoUrl", "/branding/defaults/vastravilla-logo-primary.svg", "Primary logo URL (light backgrounds)"),
        ("BrandingLogoDarkUrl", "/branding/defaults/vastravilla-logo-primary.svg", "Logo for dark backgrounds (optional)"),
        ("BrandingSymbolUrl", "/branding/defaults/vastravilla-symbol.svg", "Compact symbol / monogram for favicon and square avatars"),
        ("BrandingFaviconUrl", "/branding/defaults/vastravilla-favicon.svg", "Browser tab favicon URL (.ico, .png, or .svg)"),
        ("BrandingAppleTouchIconUrl", "/branding/defaults/vastravilla-logo-stacked.svg", "Apple touch icon for home-screen shortcuts"),
        ("BrandingHeaderDisplay", "both", "Header brand display: text, logo, or both"),
        ("BrandingLogoHeight", "36", "Logo height in pixels in the site header"),
        ("BrandingThemeColor", "#0A0A0A", "Browser theme color and PWA accent"),
        ("BrandingBackgroundColor", "#F5F0E8", "PWA splash / background color"),
        ("BrandingLogoColor", "#0A0A0A", "Logo tint / recolor in the storefront header"),
        ("BrandingBrandNameColor", "#0A0A0A", "Brand name text color in header and footer"),
        ("BrandingApplyLogoTint", "true", "Recolor logo with Logo color (disable to keep original artwork colors)")
    ];

    public static BrandingSettingsDto FromSettings(IEnumerable<WebsiteSettingDto> settings)
    {
        var all = settings.ToList();
        var map = all
            .Where(s => string.Equals(s.Group, GroupName, StringComparison.OrdinalIgnoreCase)
                        || s.Key.StartsWith("Branding", StringComparison.OrdinalIgnoreCase)
                        || s.Key is "StoreName" or "Tagline")
            .GroupBy(s => s.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Value ?? "", StringComparer.OrdinalIgnoreCase);

        string Get(string key, string fallback = "") =>
            map.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : fallback;

        int GetInt(string key, int fallback) =>
            int.TryParse(Get(key), out var n) && n > 0 ? n : fallback;

        bool GetBool(string key, bool fallback = true) =>
            bool.TryParse(Get(key, fallback ? "true" : "false"), out var b) ? b : fallback;

        var storeName = Get("BrandingStoreName");
        if (string.IsNullOrWhiteSpace(storeName))
            storeName = Get("StoreName", "LuxeWear");

        var tagline = Get("BrandingTagline");
        if (string.IsNullOrWhiteSpace(tagline))
            tagline = Get("Tagline", "Wear the extraordinary");

        var headerDisplay = Get("BrandingHeaderDisplay", "text").Trim().ToLowerInvariant();
        if (headerDisplay is not ("text" or "logo" or "both"))
            headerDisplay = "text";

        return new BrandingSettingsDto
        {
            StoreName = storeName,
            Tagline = tagline,
            LogoUrl = Get("BrandingLogoUrl", "/branding/defaults/vastravilla-logo-primary.svg"),
            LogoDarkUrl = Get("BrandingLogoDarkUrl", "/branding/defaults/vastravilla-logo-primary.svg"),
            SymbolUrl = Get("BrandingSymbolUrl", "/branding/defaults/vastravilla-symbol.svg"),
            FaviconUrl = Get("BrandingFaviconUrl", "/branding/defaults/vastravilla-favicon.svg"),
            AppleTouchIconUrl = Get("BrandingAppleTouchIconUrl", "/branding/defaults/vastravilla-logo-stacked.svg"),
            HeaderDisplay = headerDisplay,
            LogoHeight = GetInt("BrandingLogoHeight", 36),
            ThemeColor = Get("BrandingThemeColor", "#1A1A1A"),
            BackgroundColor = Get("BrandingBackgroundColor", "#F8F5F0"),
            LogoColor = Get("BrandingLogoColor", "#0A0A0A"),
            BrandNameColor = Get("BrandingBrandNameColor", "#0A0A0A"),
            ApplyLogoTint = GetBool("BrandingApplyLogoTint", true)
        };
    }

    public List<WebsiteSettingDto> ToSettings() =>
    [
        Setting("BrandingStoreName", StoreName, "Primary brand / store name"),
        Setting("BrandingTagline", Tagline, "Footer tagline"),
        Setting("BrandingLogoUrl", LogoUrl, "Primary logo URL"),
        Setting("BrandingLogoDarkUrl", LogoDarkUrl, "Logo for dark backgrounds"),
        Setting("BrandingSymbolUrl", SymbolUrl, "Compact symbol / monogram"),
        Setting("BrandingFaviconUrl", FaviconUrl, "Favicon URL"),
        Setting("BrandingAppleTouchIconUrl", AppleTouchIconUrl, "Apple touch icon URL"),
        Setting("BrandingHeaderDisplay", HeaderDisplay, "Header display mode: text, logo, both"),
        Setting("BrandingLogoHeight", LogoHeight.ToString(), "Logo height in px"),
        Setting("BrandingThemeColor", ThemeColor, "Browser theme color"),
        Setting("BrandingBackgroundColor", BackgroundColor, "PWA background color"),
        Setting("BrandingLogoColor", LogoColor, "Logo tint / recolor"),
        Setting("BrandingBrandNameColor", BrandNameColor, "Brand name text color"),
        Setting("BrandingApplyLogoTint", ApplyLogoTint ? "true" : "false", "Recolor logo with Logo color")
    ];

    /// <summary>Sync legacy General + SEO site name keys when branding is saved.</summary>
    public List<WebsiteSettingDto> ToSyncedSettings()
    {
        var list = ToSettings();
        list.Add(new WebsiteSettingDto
        {
            Key = "StoreName",
            Value = StoreName?.Trim() ?? "LuxeWear",
            Group = "General",
            Description = "Brand name"
        });
        list.Add(new WebsiteSettingDto
        {
            Key = "Tagline",
            Value = Tagline?.Trim() ?? string.Empty,
            Group = "General",
            Description = "Brand tagline"
        });
        list.Add(new WebsiteSettingDto
        {
            Key = "SeoSiteName",
            Value = StoreName?.Trim() ?? "LuxeWear",
            Group = "SEO",
            Description = "Brand / site name used in titles and Open Graph"
        });
        list.Add(new WebsiteSettingDto
        {
            Key = "SeoOgSiteName",
            Value = StoreName?.Trim() ?? "LuxeWear",
            Group = "SEO",
            Description = "Open Graph site name"
        });
        return list;
    }

    private static WebsiteSettingDto Setting(string key, string? value, string description) => new()
    {
        Key = key,
        Value = value?.Trim() ?? string.Empty,
        Group = GroupName,
        Description = description
    };
}
