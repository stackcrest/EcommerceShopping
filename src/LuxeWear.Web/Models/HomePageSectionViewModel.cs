using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.DTOs.Cms;

namespace LuxeWear.Web.Models;

public class HomePageSectionViewModel
{
    public required HomepageDto Home { get; init; }
    public required HomePageSectionConfig Section { get; init; }
    public required HomePageLayoutConfig Layout { get; init; }

    public string ResolveTitle()
    {
        if (!string.IsNullOrWhiteSpace(Section.TitleSettingKey)
            && Home.WebsiteSettings.TryGetValue(Section.TitleSettingKey, out var fromSettings)
            && !string.IsNullOrWhiteSpace(fromSettings))
            return fromSettings!;

        return string.IsNullOrWhiteSpace(Section.SectionTitle) ? "Section" : Section.SectionTitle;
    }

    public IReadOnlyList<ProductListDto> ResolveProducts()
    {
        var primary = PickSource(Section.ProductSource);
        if (primary.Count > 0)
            return primary.Take(Math.Max(1, Section.ProductsToShow)).ToList();

        if (!string.IsNullOrWhiteSpace(Section.FallbackProductSource))
        {
            var fallback = PickSource(Section.FallbackProductSource!);
            return fallback.Take(Math.Max(1, Section.ProductsToShow)).ToList();
        }

        return Array.Empty<ProductListDto>();
    }

    private IReadOnlyList<ProductListDto> PickSource(string source) =>
        source.Trim().ToLowerInvariant() switch
        {
            "newarrivals" or "new_arrivals" or "new-arrivals" => Home.NewArrivals,
            "bestsellers" or "best_sellers" => Home.FeaturedProducts,
            _ => Home.FeaturedProducts
        };

    public string SectionStyle()
    {
        var s = Section.Spacing ?? new HomePageSpacingConfig();
        var r = Section.Responsive ?? new HomePageResponsiveConfig();
        return string.Join(';',
            $"--hp-mt:{s.MarginTop}px",
            $"--hp-mb:{s.MarginBottom}px",
            $"--hp-px:{s.PaddingHorizontal}px",
            $"--hp-title-gap:{s.TitleSpacing}px",
            $"--hp-cols-d:{Math.Max(1, r.Desktop?.Columns ?? 4)}",
            $"--hp-cols-t:{Math.Max(1, r.Tablet?.Columns ?? 3)}",
            $"--hp-cols-m:{Math.Max(1, r.Mobile?.Columns ?? 2)}",
            $"--hp-gap-d:{r.Desktop?.Gap ?? 16}px",
            $"--hp-gap-t:{r.Tablet?.Gap ?? 14}px",
            $"--hp-gap-m:{r.Mobile?.Gap ?? 10}px",
            $"--hp-card-w-d:{r.Desktop?.CardWidth ?? "auto"}",
            $"--hp-card-max-d:{r.Desktop?.MaxCardWidth ?? "none"}",
            $"--hp-card-w-m:{r.Mobile?.CardWidth ?? "78vw"}",
            $"--hp-card-max-m:{r.Mobile?.MaxCardWidth ?? "22rem"}",
            $"--hp-layout-d:{(Section.Layout?.Desktop ?? "GRID").ToLowerInvariant()}",
            $"--hp-layout-t:{(Section.Layout?.Tablet ?? "GRID").ToLowerInvariant()}",
            $"--hp-layout-m:{(Section.Layout?.Mobile ?? "HORIZONTAL_SCROLL").ToLowerInvariant()}"
        );
    }

    public string SliderDataAttributes()
    {
        var sl = Section.Slider ?? new HomePageSliderConfig();
        return string.Join(' ',
            $"data-hp-slider",
            $"data-autoplay=\"{(sl.AutoPlay ? "true" : "false")}\"",
            $"data-interval=\"{Math.Max(0, sl.AutoPlayInterval)}\"",
            $"data-infinite=\"{(sl.Infinite ? "true" : "false")}\"",
            $"data-arrows=\"{(sl.ShowArrows ? "true" : "false")}\"",
            $"data-dots=\"{(sl.ShowDots ? "true" : "false")}\"",
            $"data-swipe=\"{(sl.Swipe ? "true" : "false")}\"",
            $"data-snap=\"{(sl.Snap ? "true" : "false")}\"",
            $"data-pause-hover=\"{(sl.PauseOnHover ? "true" : "false")}\"",
            $"data-duration=\"{Math.Max(100, sl.TransitionDuration)}\"",
            $"data-gap=\"{sl.Gap}\"",
            $"data-slides-d=\"{Math.Max(1, sl.DesktopSlides)}\"",
            $"data-slides-t=\"{Math.Max(1, sl.TabletSlides)}\"",
            $"data-slides-m=\"{Math.Max(1, sl.MobileSlides)}\""
        );
    }
}
