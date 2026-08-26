using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Domain.Enums;

namespace LuxeWear.Application.DTOs.Cms;

public class BannerDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? MobileImageUrl { get; set; }
    /// <summary>Optional MP4/WebM used by the mobile cinema hero.</summary>
    public string? VideoUrl { get; set; }
    public string? LinkUrl { get; set; }
    public string? LinkText { get; set; }
    public BannerType Type { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
}

public class MenuItemDto
{
    public Guid Id { get; set; }
    public Guid MenuId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Url { get; set; }
    public int DisplayOrder { get; set; }
    public bool OpenInNewTab { get; set; }
    public string? CssClass { get; set; }
    public string? IconClass { get; set; }
    public List<MenuItemDto> Children { get; set; } = new();
}

public class MenuDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public List<MenuItemDto> Items { get; set; } = new();
}

public class CmsPageDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? MetaTitle { get; set; }
    public string? MetaDescription { get; set; }
    public bool IsPublished { get; set; }
    public DateTime? PublishedAt { get; set; }
    public string? Template { get; set; }
}

public class ThemeSettingDto
{
    public Guid Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
}

public class WebsiteSettingDto
{
    public Guid Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Group { get; set; }
    public string? Description { get; set; }
}

public class BlogPostDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Excerpt { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? FeaturedImageUrl { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
    public DateTime? PublishedAt { get; set; }
    public int ViewCount { get; set; }
    public string? MetaTitle { get; set; }
    public string? MetaDescription { get; set; }
}

public class FaqDto
{
    public Guid Id { get; set; }
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public string? Category { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
}

public class TestimonialDto
{
    public Guid Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string Content { get; set; } = string.Empty;
    public int Rating { get; set; }
    public bool IsApproved { get; set; }
    public int DisplayOrder { get; set; }
}

public class HomepageDto
{
    public List<BannerDto> HeroBanners { get; set; } = new();
    public List<BannerDto> PromoBanners { get; set; } = new();
    public List<ProductListDto> FeaturedProducts { get; set; } = new();
    public List<ProductListDto> NewArrivals { get; set; } = new();
    public List<BrandDto> FeaturedBrands { get; set; } = new();
    public List<CategoryDto> FeaturedCategories { get; set; } = new();
    public List<CollectionDto> FeaturedCollections { get; set; } = new();
    public List<TestimonialDto> Testimonials { get; set; } = new();
    public List<BlogPostDto> LatestPosts { get; set; } = new();
    public Dictionary<string, string> ThemeSettings { get; set; } = new();
    public Dictionary<string, string> WebsiteSettings { get; set; } = new();
    /// <summary>SuperAdmin-managed layout config that drives section order, visibility, and UI.</summary>
    public HomePageLayoutConfig Layout { get; set; } = HomePageLayoutConfig.CreateDefault();
}
