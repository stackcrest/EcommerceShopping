using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.DTOs.Marketing;

namespace LuxeWear.Application.Interfaces;

public interface ICmsService
{
    Task<Result<HomepageDto>> GetHomepageAsync(CancellationToken cancellationToken = default);
    Task<Result<CmsPageDto>> GetPageBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<Result<CmsPageDto>> GetPageByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<CmsPageDto>>> GetPagesAsync(CancellationToken cancellationToken = default);
    Task<Result<CmsPageDto>> CreatePageAsync(CmsPageDto dto, CancellationToken cancellationToken = default);
    Task<Result<CmsPageDto>> UpdatePageAsync(CmsPageDto dto, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<FaqDto>>> GetFaqsAsync(CancellationToken cancellationToken = default);
    Task<Result<FaqDto>> CreateFaqAsync(FaqDto dto, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<TestimonialDto>>> GetTestimonialsAsync(CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<MenuDto>>> GetMenusAsync(bool activeOnly = true, CancellationToken cancellationToken = default);
    Task<Result<MenuDto>> GetMenuByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<MenuDto>> CreateMenuAsync(MenuDto dto, CancellationToken cancellationToken = default);
    Task<Result<MenuDto>> UpdateMenuAsync(MenuDto dto, CancellationToken cancellationToken = default);
    Task<Result> UpdateMenuItemsAsync(IReadOnlyList<MenuItemDto> items, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<ThemeSettingDto>>> GetThemeSettingsAsync(CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<ThemeSettingDto>>> UpdateThemeSettingsAsync(IReadOnlyList<ThemeSettingDto> settings, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<WebsiteSettingDto>>> GetWebsiteSettingsAsync(CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<WebsiteSettingDto>>> UpdateWebsiteSettingsAsync(IReadOnlyList<WebsiteSettingDto> settings, CancellationToken cancellationToken = default);
    Task<Result<WebsiteSettingDto>> CreateWebsiteSettingAsync(WebsiteSettingDto dto, CancellationToken cancellationToken = default);
    Task<Result> DeleteWebsiteSettingAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<HomePageLayoutConfig>> GetHomePageLayoutAsync(CancellationToken cancellationToken = default);
    Task<Result<HomePageLayoutConfig>> SaveHomePageLayoutAsync(HomePageLayoutConfig config, CancellationToken cancellationToken = default);
}

public interface IBannerService
{
    Task<Result<IReadOnlyList<BannerDto>>> GetActiveAsync(CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<BannerDto>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Result<BannerDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<BannerDto>> CreateAsync(BannerDto dto, CancellationToken cancellationToken = default);
    Task<Result<BannerDto>> UpdateAsync(BannerDto dto, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IBlogService
{
    Task<Result<PagedResult<BlogPostDto>>> GetPublishedAsync(int page = 1, int pageSize = 10, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<BlogPostDto>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Result<BlogPostDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<BlogPostDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<Result<BlogPostDto>> CreateAsync(BlogPostDto dto, CancellationToken cancellationToken = default);
    Task<Result<BlogPostDto>> UpdateAsync(BlogPostDto dto, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ICouponService
{
    Task<Result<IReadOnlyList<CouponDto>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Result<CouponDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<CouponApplicationResultDto>> ValidateAndApplyAsync(string code, string? userId, decimal subTotal, CancellationToken cancellationToken = default);
    Task<Result<CouponDto>> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<Result<CouponDto>> CreateAsync(CouponDto dto, CancellationToken cancellationToken = default);
    Task<Result<CouponDto>> UpdateAsync(CouponDto dto, CancellationToken cancellationToken = default);
    Task<Result> DeactivateAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IPromotionService
{
    Task<Result<IReadOnlyList<PromotionDto>>> GetActiveAsync(CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<PromotionDto>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Result<PromotionDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<PromotionDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<Result<PromotionDto>> CreateAsync(PromotionDto dto, CancellationToken cancellationToken = default);
    Task<Result<PromotionDto>> UpdateAsync(PromotionDto dto, CancellationToken cancellationToken = default);
    Task<Result> DeactivateAsync(Guid id, CancellationToken cancellationToken = default);
}
