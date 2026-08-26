using System.Text.Json;
using System.Text.Json.Serialization;

namespace LuxeWear.Application.DTOs.Cms;

/// <summary>
/// Frontend-driven homepage layout. Stored as JSON in WebsiteSettings (HomePageLayoutConfig).
/// Managed only by SuperAdmin; storefront consumes it to render sections dynamically.
/// </summary>
public class HomePageLayoutConfig
{
    public const string SettingKey = "HomePageLayoutConfig";
    public const string SettingGroup = "Homepage";
    public const string CacheKey = "lw:homepage-layout-config";

    public int Version { get; set; } = 1;
    public HomePageThemeConfig Theme { get; set; } = new();
    public HomePageProductCardConfig ProductCard { get; set; } = new();
    public List<HomePageSectionConfig> Sections { get; set; } = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static string Serialize(HomePageLayoutConfig config) =>
        JsonSerializer.Serialize(config ?? CreateDefault(), JsonOptions);

    public static bool TryDeserialize(string? json, out HomePageLayoutConfig config)
    {
        config = CreateDefault();
        if (string.IsNullOrWhiteSpace(json))
            return false;

        try
        {
            var parsed = JsonSerializer.Deserialize<HomePageLayoutConfig>(json, JsonOptions);
            if (parsed?.Sections is not { Count: > 0 })
                return false;
            config = Normalize(parsed);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static HomePageLayoutConfig Deserialize(string? json)
    {
        return TryDeserialize(json, out var config) ? config : CreateDefault();
    }

    public static HomePageLayoutConfig Normalize(HomePageLayoutConfig config)
    {
        config.Theme ??= new HomePageThemeConfig();
        config.ProductCard ??= new HomePageProductCardConfig();
        config.Sections ??= new List<HomePageSectionConfig>();
        if (config.Sections.Count == 0)
            config.Sections = CreateDefault().Sections;

        foreach (var section in config.Sections)
        {
            section.Id = string.IsNullOrWhiteSpace(section.Id) ? Guid.NewGuid().ToString("N")[..8] : section.Id;
            section.SectionType = string.IsNullOrWhiteSpace(section.SectionType) ? HomePageSectionTypes.CustomHtml : section.SectionType.Trim().ToUpperInvariant();
            section.Layout ??= new HomePageLayoutModes();
            section.Responsive ??= new HomePageResponsiveConfig();
            section.Spacing ??= new HomePageSpacingConfig();
            section.Slider ??= new HomePageSliderConfig();
            section.ProductSource = string.IsNullOrWhiteSpace(section.ProductSource) ? "featured" : section.ProductSource.Trim().ToLowerInvariant();
            if (section.ProductsToShow <= 0) section.ProductsToShow = 8;
            section.ViewAllText ??= "View all";
        }

        config.Sections = config.Sections.OrderBy(s => s.DisplayOrder).ToList();
        return config;
    }

    public IEnumerable<HomePageSectionConfig> VisibleSections() =>
        Sections.Where(s => s.IsVisible).OrderBy(s => s.DisplayOrder);

    public static HomePageLayoutConfig CreateDefault() => new()
    {
        Version = 1,
        Theme = new HomePageThemeConfig(),
        ProductCard = new HomePageProductCardConfig(),
        Sections =
        [
            new()
            {
                Id = "hero",
                SectionType = HomePageSectionTypes.HeroCinema,
                SectionTitle = "Hero",
                IsVisible = true,
                DisplayOrder = 10,
                Layout = new HomePageLayoutModes { Desktop = "FULL_WIDTH", Tablet = "FULL_WIDTH", Mobile = "FULL_WIDTH" }
            },
            new()
            {
                Id = "lookbook",
                SectionType = HomePageSectionTypes.LookbookMarquee,
                SectionTitle = "Lookbook",
                IsVisible = true,
                DisplayOrder = 20,
                Slider = new HomePageSliderConfig
                {
                    AutoPlay = true,
                    AutoPlayInterval = 0,
                    Infinite = true,
                    ShowArrows = false,
                    ShowDots = false,
                    PauseOnHover = true
                }
            },
            new()
            {
                Id = "trust",
                SectionType = HomePageSectionTypes.TrustBar,
                SectionTitle = "Trust",
                IsVisible = true,
                DisplayOrder = 30
            },
            new()
            {
                Id = "seasonal",
                SectionType = HomePageSectionTypes.Collections,
                SectionTitle = "Seasonal edits",
                TitleSettingKey = "HomeSeasonalEditsTitle",
                IsVisible = true,
                DisplayOrder = 40,
                ProductsToShow = 4,
                ShowViewAll = true,
                ViewAllText = "Shop all",
                ViewAllUrl = "/Shop",
                Layout = new HomePageLayoutModes { Desktop = "GRID", Tablet = "GRID", Mobile = "GRID" },
                Responsive = new HomePageResponsiveConfig
                {
                    Desktop = new HomePageBreakpointConfig { Columns = 4, Gap = 0 },
                    Tablet = new HomePageBreakpointConfig { Columns = 2, Gap = 0 },
                    Mobile = new HomePageBreakpointConfig { Columns = 1, Gap = 0 }
                },
                Spacing = new HomePageSpacingConfig { MarginTop = 0, MarginBottom = 0, PaddingHorizontal = 0 }
            },
            new()
            {
                Id = "new-arrivals",
                SectionType = HomePageSectionTypes.ProductSection,
                SectionTitle = "New arrivals",
                TitleSettingKey = "HomeNewArrivalsTitle",
                ProductSource = "newArrivals",
                FallbackProductSource = "featured",
                IsVisible = true,
                DisplayOrder = 50,
                ProductsToShow = 10,
                ShowViewAll = true,
                ViewAllText = "Shop new",
                ViewAllUrl = "/Shop?IsNewArrival=true",
                Layout = new HomePageLayoutModes
                {
                    Desktop = "HORIZONTAL_SCROLL",
                    Tablet = "HORIZONTAL_SCROLL",
                    Mobile = "HORIZONTAL_SCROLL"
                },
                Responsive = new HomePageResponsiveConfig
                {
                    Desktop = new HomePageBreakpointConfig { Columns = 3, Gap = 0, CardWidth = "32vw", MaxCardWidth = "26rem" },
                    Tablet = new HomePageBreakpointConfig { Columns = 2, Gap = 0, CardWidth = "45vw" },
                    Mobile = new HomePageBreakpointConfig { Columns = 1, Gap = 0, CardWidth = "78vw", MaxCardWidth = "22rem" }
                },
                Slider = new HomePageSliderConfig
                {
                    AutoPlay = false,
                    ShowArrows = false,
                    ShowDots = false,
                    Infinite = false,
                    Swipe = true,
                    Snap = true
                },
                Spacing = new HomePageSpacingConfig { MarginTop = 0, MarginBottom = 0, PaddingHorizontal = 0 }
            },
            new()
            {
                Id = "category-groups",
                SectionType = HomePageSectionTypes.CategoryProductGroups,
                SectionTitle = "Shop by category",
                ProductSource = "featured",
                IsVisible = true,
                DisplayOrder = 60,
                ProductsToShow = 4,
                MaxGroups = 3,
                ShowViewAll = true,
                ViewAllText = "View all",
                ViewAllUrl = "/Shop",
                Layout = new HomePageLayoutModes { Desktop = "GRID", Tablet = "GRID", Mobile = "GRID" },
                Responsive = new HomePageResponsiveConfig
                {
                    Desktop = new HomePageBreakpointConfig { Columns = 4, Gap = 16 },
                    Tablet = new HomePageBreakpointConfig { Columns = 3, Gap = 14 },
                    Mobile = new HomePageBreakpointConfig { Columns = 2, Gap = 10 }
                }
            },
            new()
            {
                Id = "brands",
                SectionType = HomePageSectionTypes.Brands,
                SectionTitle = "Brands we carry",
                TitleSettingKey = "HomeBrandsTitle",
                IsVisible = true,
                DisplayOrder = 70,
                ProductsToShow = 5,
                ShowViewAll = true,
                ViewAllText = "All brands",
                ViewAllUrl = "/Brand",
                Layout = new HomePageLayoutModes { Desktop = "GRID", Tablet = "GRID", Mobile = "HORIZONTAL_SCROLL" }
            },
            new()
            {
                Id = "promo-banner",
                SectionType = HomePageSectionTypes.PromoBanner,
                SectionTitle = "Promo banner",
                IsVisible = true,
                DisplayOrder = 80
            },
            new()
            {
                Id = "promo-band",
                SectionType = HomePageSectionTypes.PromoBand,
                SectionTitle = "Members private sale",
                IsVisible = true,
                DisplayOrder = 90
            },
            new()
            {
                Id = "testimonials",
                SectionType = HomePageSectionTypes.Testimonials,
                SectionTitle = "From the fitting room",
                Eyebrow = "Voices",
                Subtitle = "Clients on craft, fit, and finish.",
                IsVisible = true,
                DisplayOrder = 100,
                ProductsToShow = 3
            },
            new()
            {
                Id = "journal",
                SectionType = HomePageSectionTypes.Blog,
                SectionTitle = "Stories from the house",
                Eyebrow = "Journal",
                Subtitle = "Fabric notes, city edits, and seasonal essays.",
                IsVisible = true,
                DisplayOrder = 110,
                ProductsToShow = 3,
                ShowViewAll = true,
                ViewAllText = "Read more",
                ViewAllUrl = "/Blog"
            },
            new()
            {
                Id = "newsletter",
                SectionType = HomePageSectionTypes.Newsletter,
                SectionTitle = "Private client notes",
                IsVisible = true,
                DisplayOrder = 120
            },
            new()
            {
                Id = "faq",
                SectionType = HomePageSectionTypes.Faq,
                SectionTitle = "House notes",
                IsVisible = true,
                DisplayOrder = 130
            }
        ]
    };
}

public static class HomePageSectionTypes
{
    public const string HeroCinema = "HERO_CINEMA";
    public const string LookbookMarquee = "LOOKBOOK_MARQUEE";
    public const string TrustBar = "TRUST_BAR";
    public const string Collections = "COLLECTIONS";
    public const string Categories = "CATEGORIES";
    public const string ProductSection = "PRODUCT_SECTION";
    public const string CategoryProductGroups = "CATEGORY_PRODUCT_GROUPS";
    public const string Brands = "BRANDS";
    public const string PromoBanner = "PROMO_BANNER";
    public const string PromoBand = "PROMO_BAND";
    public const string Testimonials = "TESTIMONIALS";
    public const string Blog = "BLOG";
    public const string Newsletter = "NEWSLETTER";
    public const string Faq = "FAQ";
    public const string CustomHtml = "CUSTOM_HTML";
    public const string Banner = "BANNER";
    public const string Slider = "SLIDER";
}

public class HomePageThemeConfig
{
    public int BorderRadius { get; set; } = 0;
    public int SectionSpacing { get; set; } = 32;
    public int CardSpacing { get; set; } = 16;
    public int ContainerPadding { get; set; } = 20;
    public int ContainerPaddingMobile { get; set; } = 12;
    public int HeadingFontSize { get; set; } = 24;
    public int MobileHeadingFontSize { get; set; } = 18;
}

public class HomePageProductCardConfig
{
    public bool ShowWishlist { get; set; } = true;
    public bool ShowRating { get; set; } = false;
    public bool ShowDiscount { get; set; } = true;
    public bool ShowAddToCart { get; set; } = true;
    public bool ShowQuickView { get; set; } = true;
    public string ImageRatio { get; set; } = "3:4.4";
    public int BorderRadius { get; set; } = 0;
}

public class HomePageSectionConfig
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string SectionType { get; set; } = HomePageSectionTypes.ProductSection;
    public string SectionTitle { get; set; } = string.Empty;
    public string? Eyebrow { get; set; }
    public string? Subtitle { get; set; }
    /// <summary>Optional WebsiteSettings key that overrides SectionTitle when present.</summary>
    public string? TitleSettingKey { get; set; }
    public bool IsVisible { get; set; } = true;
    public int DisplayOrder { get; set; }
    public int ProductsToShow { get; set; } = 8;
    public int MaxGroups { get; set; } = 3;
    /// <summary>newArrivals | featured | bestSellers</summary>
    public string ProductSource { get; set; } = "featured";
    public string? FallbackProductSource { get; set; }
    public bool ShowViewAll { get; set; }
    public string? ViewAllText { get; set; }
    public string? ViewAllUrl { get; set; }
    public string? CustomHtml { get; set; }
    public string? ImageUrl { get; set; }
    public string? MobileImageUrl { get; set; }
    public string? ButtonText { get; set; }
    public string? RedirectUrl { get; set; }
    public string? CardStyle { get; set; }
    public HomePageLayoutModes Layout { get; set; } = new();
    public HomePageResponsiveConfig Responsive { get; set; } = new();
    public HomePageSpacingConfig Spacing { get; set; } = new();
    public HomePageSliderConfig Slider { get; set; } = new();
}

public class HomePageLayoutModes
{
    public string Desktop { get; set; } = "GRID";
    public string Tablet { get; set; } = "GRID";
    public string Mobile { get; set; } = "HORIZONTAL_SCROLL";
}

public class HomePageResponsiveConfig
{
    public HomePageBreakpointConfig Desktop { get; set; } = new() { Columns = 4, Gap = 16 };
    public HomePageBreakpointConfig Tablet { get; set; } = new() { Columns = 3, Gap = 14 };
    public HomePageBreakpointConfig Mobile { get; set; } = new() { Columns = 2, Gap = 10 };
}

public class HomePageBreakpointConfig
{
    public int Columns { get; set; } = 4;
    public int Gap { get; set; } = 16;
    public int? ContainerPadding { get; set; }
    public string? CardWidth { get; set; }
    public string? MaxCardWidth { get; set; }
    public string? CardHeight { get; set; }
    public string? ImageRatio { get; set; }
}

public class HomePageSpacingConfig
{
    public int MarginTop { get; set; } = 24;
    public int MarginBottom { get; set; } = 24;
    public int PaddingHorizontal { get; set; } = 16;
    public int TitleSpacing { get; set; } = 16;
}

public class HomePageSliderConfig
{
    public bool AutoPlay { get; set; }
    public int AutoPlayInterval { get; set; } = 4000;
    public bool Infinite { get; set; } = true;
    public bool ShowArrows { get; set; }
    public bool ShowDots { get; set; }
    public int TransitionDuration { get; set; } = 450;
    public int DesktopSlides { get; set; } = 1;
    public int TabletSlides { get; set; } = 1;
    public int MobileSlides { get; set; } = 1;
    public int SlidesToScroll { get; set; } = 1;
    public int Gap { get; set; } = 12;
    public bool Swipe { get; set; } = true;
    public bool Snap { get; set; } = true;
    public bool PauseOnHover { get; set; } = true;
}
