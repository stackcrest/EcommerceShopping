namespace LuxeWear.Application.DTOs.Cms;

/// <summary>
/// Typed SuperAdmin SEO settings backed by WebsiteSetting Group = "SEO".
/// </summary>
public class SeoSettingsDto
{
    public const string GroupName = "SEO";

    public string SiteName { get; set; } = "LuxeWear";
    public string DefaultTitle { get; set; } = "LuxeWear";
    public string TitleSeparator { get; set; } = "—";
    public string DefaultDescription { get; set; } = "LuxeWear — contemporary luxury fashion.";
    public string DefaultKeywords { get; set; } = "luxury fashion, designer wear, LuxeWear";
    public string CanonicalBaseUrl { get; set; } = "";
    public string RobotsDefault { get; set; } = "index,follow";
    public string OgType { get; set; } = "website";
    public string OgImage { get; set; } = "";
    public string OgSiteName { get; set; } = "LuxeWear";
    public string TwitterCard { get; set; } = "summary_large_image";
    public string TwitterHandle { get; set; } = "";
    public string GoogleSiteVerification { get; set; } = "";
    public string BingSiteVerification { get; set; } = "";
    public string GoogleAnalyticsId { get; set; } = "";
    public string FacebookPixelId { get; set; } = "";
    public bool SitemapEnabled { get; set; } = true;
    public bool NoIndexStorefront { get; set; }

    public static IReadOnlyList<(string Key, string DefaultValue, string Description)> Definitions { get; } =
    [
        ("SeoSiteName", "LuxeWear", "Brand / site name used in titles and Open Graph"),
        ("SeoDefaultTitle", "LuxeWear", "Fallback page title when a page does not set one"),
        ("SeoTitleSeparator", "—", "Separator between page title and site name"),
        ("SeoDefaultDescription", "LuxeWear — contemporary luxury fashion.", "Default meta description"),
        ("SeoDefaultKeywords", "luxury fashion, designer wear, LuxeWear", "Default meta keywords"),
        ("SeoCanonicalBaseUrl", "", "Base storefront URL for canonical links (e.g. https://www.luxewear.com)"),
        ("SeoRobotsDefault", "index,follow", "Default robots meta directive"),
        ("SeoOgType", "website", "Default Open Graph type"),
        ("SeoOgImage", "", "Default Open Graph / social share image URL"),
        ("SeoOgSiteName", "LuxeWear", "Open Graph site name"),
        ("SeoTwitterCard", "summary_large_image", "Twitter card type"),
        ("SeoTwitterHandle", "", "Twitter / X handle without @"),
        ("SeoGoogleSiteVerification", "", "Google Search Console verification token"),
        ("SeoBingSiteVerification", "", "Bing Webmaster verification token"),
        ("SeoGoogleAnalyticsId", "", "Google Analytics measurement ID (G-XXXX)"),
        ("SeoFacebookPixelId", "", "Meta / Facebook Pixel ID"),
        ("SeoSitemapEnabled", "true", "Expose sitemap endpoint when true"),
        ("SeoNoIndexStorefront", "false", "Force noindex on the entire storefront")
    ];

    public static SeoSettingsDto FromSettings(IEnumerable<WebsiteSettingDto> settings)
    {
        var map = settings
            .Where(s => string.Equals(s.Group, GroupName, StringComparison.OrdinalIgnoreCase)
                        || s.Key.StartsWith("Seo", StringComparison.OrdinalIgnoreCase))
            .GroupBy(s => s.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Value ?? "", StringComparer.OrdinalIgnoreCase);

        string Get(string key, string fallback = "") =>
            map.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : fallback;

        bool GetBool(string key, bool fallback = false) =>
            bool.TryParse(Get(key, fallback ? "true" : "false"), out var b) ? b : fallback;

        return new SeoSettingsDto
        {
            SiteName = Get("SeoSiteName", "LuxeWear"),
            DefaultTitle = Get("SeoDefaultTitle", "LuxeWear"),
            TitleSeparator = Get("SeoTitleSeparator", "—"),
            DefaultDescription = Get("SeoDefaultDescription", "LuxeWear — contemporary luxury fashion."),
            DefaultKeywords = Get("SeoDefaultKeywords", "luxury fashion, designer wear, LuxeWear"),
            CanonicalBaseUrl = Get("SeoCanonicalBaseUrl"),
            RobotsDefault = Get("SeoRobotsDefault", "index,follow"),
            OgType = Get("SeoOgType", "website"),
            OgImage = Get("SeoOgImage"),
            OgSiteName = Get("SeoOgSiteName", "LuxeWear"),
            TwitterCard = Get("SeoTwitterCard", "summary_large_image"),
            TwitterHandle = Get("SeoTwitterHandle"),
            GoogleSiteVerification = Get("SeoGoogleSiteVerification"),
            BingSiteVerification = Get("SeoBingSiteVerification"),
            GoogleAnalyticsId = Get("SeoGoogleAnalyticsId"),
            FacebookPixelId = Get("SeoFacebookPixelId"),
            SitemapEnabled = GetBool("SeoSitemapEnabled", true),
            NoIndexStorefront = GetBool("SeoNoIndexStorefront")
        };
    }

    public List<WebsiteSettingDto> ToSettings() =>
    [
        Setting("SeoSiteName", SiteName, "Brand / site name used in titles and Open Graph"),
        Setting("SeoDefaultTitle", DefaultTitle, "Fallback page title when a page does not set one"),
        Setting("SeoTitleSeparator", TitleSeparator, "Separator between page title and site name"),
        Setting("SeoDefaultDescription", DefaultDescription, "Default meta description"),
        Setting("SeoDefaultKeywords", DefaultKeywords, "Default meta keywords"),
        Setting("SeoCanonicalBaseUrl", CanonicalBaseUrl, "Base storefront URL for canonical links"),
        Setting("SeoRobotsDefault", RobotsDefault, "Default robots meta directive"),
        Setting("SeoOgType", OgType, "Default Open Graph type"),
        Setting("SeoOgImage", OgImage, "Default Open Graph / social share image URL"),
        Setting("SeoOgSiteName", OgSiteName, "Open Graph site name"),
        Setting("SeoTwitterCard", TwitterCard, "Twitter card type"),
        Setting("SeoTwitterHandle", TwitterHandle, "Twitter / X handle without @"),
        Setting("SeoGoogleSiteVerification", GoogleSiteVerification, "Google Search Console verification token"),
        Setting("SeoBingSiteVerification", BingSiteVerification, "Bing Webmaster verification token"),
        Setting("SeoGoogleAnalyticsId", GoogleAnalyticsId, "Google Analytics measurement ID"),
        Setting("SeoFacebookPixelId", FacebookPixelId, "Meta / Facebook Pixel ID"),
        Setting("SeoSitemapEnabled", SitemapEnabled ? "true" : "false", "Expose sitemap endpoint when true"),
        Setting("SeoNoIndexStorefront", NoIndexStorefront ? "true" : "false", "Force noindex on the entire storefront")
    ];

    private static WebsiteSettingDto Setting(string key, string? value, string description) => new()
    {
        Key = key,
        Value = value?.Trim() ?? string.Empty,
        Group = GroupName,
        Description = description
    };
}
