using FluentValidation;
using LuxeWear.Application.Interfaces;
using LuxeWear.Application.Options;
using LuxeWear.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace LuxeWear.Application.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddOptions<StoreSettings>();

        services.AddValidatorsFromAssemblyContaining<Validators.RegisterDtoValidator>();

        // Catalog
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IBrandService, BrandService>();
        services.AddScoped<ICollectionService, CollectionService>();
        services.AddScoped<IReviewService, ReviewService>();

        // Shopping
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<IWishlistService, WishlistService>();
        services.AddScoped<ICheckoutService, CheckoutService>();

        // Orders & finance
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<ICommissionService, CommissionService>();
        services.AddScoped<ICouponService, CouponService>();
        services.AddScoped<IPromotionService, PromotionService>();

        // CMS & content
        services.AddScoped<ICmsService, CmsService>();
        services.AddScoped<IBannerService, BannerService>();
        services.AddScoped<IBlogService, BlogService>();

        // Admin & support
        services.AddScoped<IAdminDashboardService, AdminDashboardService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IChatService, ChatService>();
        services.AddScoped<IUserProfileService, UserProfileService>();

        // IAuthService, ITokenService, IEmailService, IFileStorageService, ICurrentUserService
        // are implemented in Infrastructure (Identity, JWT, SMTP, storage, HttpContext).

        return services;
    }
}
