using LuxeWear.Domain.Common;
using LuxeWear.Domain.Entities.Blog;
using LuxeWear.Domain.Entities.Catalog;
using LuxeWear.Domain.Entities.Chat;
using LuxeWear.Domain.Entities.Cms;
using LuxeWear.Domain.Entities.Finance;
using LuxeWear.Domain.Entities.Identity;
using LuxeWear.Domain.Entities.Logging;
using LuxeWear.Domain.Entities.Marketing;
using LuxeWear.Domain.Entities.Orders;
using LuxeWear.Domain.Entities.Shopping;
using LuxeWear.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace LuxeWear.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    // Catalog
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<ProductVideo> ProductVideos => Set<ProductVideo>();
    public DbSet<ProductReview> ProductReviews => Set<ProductReview>();
    public DbSet<RelatedProduct> RelatedProducts => Set<RelatedProduct>();
    public DbSet<Collection> Collections => Set<Collection>();
    public DbSet<SizeGuide> SizeGuides => Set<SizeGuide>();
    public DbSet<ProductTag> ProductTags => Set<ProductTag>();
    public DbSet<ProductProductTag> ProductProductTags => Set<ProductProductTag>();

    // Shopping
    public DbSet<Wishlist> Wishlists => Set<Wishlist>();
    public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();
    public DbSet<ShoppingCart> ShoppingCarts => Set<ShoppingCart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<CompareItem> CompareItems => Set<CompareItem>();

    // Orders
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<TrackingHistory> TrackingHistories => Set<TrackingHistory>();
    public DbSet<ReturnRequest> ReturnRequests => Set<ReturnRequest>();
    public DbSet<Refund> Refunds => Set<Refund>();

    // Marketing
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<CouponUsage> CouponUsages => Set<CouponUsage>();
    public DbSet<Promotion> Promotions => Set<Promotion>();
    public DbSet<PromotionProduct> PromotionProducts => Set<PromotionProduct>();

    // CMS
    public DbSet<CmsPage> CmsPages => Set<CmsPage>();
    public DbSet<Banner> Banners => Set<Banner>();
    public DbSet<Slider> Sliders => Set<Slider>();
    public DbSet<SliderItem> SliderItems => Set<SliderItem>();
    public DbSet<Menu> Menus => Set<Menu>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<ThemeSetting> ThemeSettings => Set<ThemeSetting>();
    public DbSet<WebsiteSetting> WebsiteSettings => Set<WebsiteSetting>();
    public DbSet<SocialMediaSetting> SocialMediaSettings => Set<SocialMediaSetting>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<Testimonial> Testimonials => Set<Testimonial>();
    public DbSet<Faq> Faqs => Set<Faq>();
    public DbSet<Lookbook> Lookbooks => Set<Lookbook>();
    public DbSet<LookbookItem> LookbookItems => Set<LookbookItem>();

    // Blog
    public DbSet<BlogPost> BlogPosts => Set<BlogPost>();
    public DbSet<BlogCategory> BlogCategories => Set<BlogCategory>();
    public DbSet<BlogTag> BlogTags => Set<BlogTag>();
    public DbSet<BlogPostTag> BlogPostTags => Set<BlogPostTag>();
    public DbSet<BlogComment> BlogComments => Set<BlogComment>();

    // Chat
    public DbSet<ChatRoom> ChatRooms => Set<ChatRoom>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    // Finance
    public DbSet<CommissionRule> CommissionRules => Set<CommissionRule>();
    public DbSet<CommissionTransaction> CommissionTransactions => Set<CommissionTransaction>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();

    // Logging
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<Notification> Notifications => Set<Notification>();

    // Identity domain
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<UserAddress> UserAddresses => Set<UserAddress>();
    public DbSet<FavouriteBrand> FavouriteBrands => Set<FavouriteBrand>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            if (!typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
                continue;

            var method = typeof(ApplicationDbContext)
                .GetMethod(nameof(SetSoftDeleteFilter), BindingFlags.NonPublic | BindingFlags.Static)!
                .MakeGenericMethod(entityType.ClrType);

            method.Invoke(null, new object[] { builder });
        }

        ConfigureIndexes(builder);
    }

    private static void SetSoftDeleteFilter<TEntity>(ModelBuilder builder)
        where TEntity : BaseEntity
    {
        builder.Entity<TEntity>().HasQueryFilter(e => !e.IsDeleted);
    }

    private static void ConfigureIndexes(ModelBuilder builder)
    {
        builder.Entity<Product>().HasIndex(p => p.Sku);
        builder.Entity<Product>().HasIndex(p => p.Slug);
        builder.Entity<Category>().HasIndex(c => c.Slug).IsUnique();
        builder.Entity<Brand>().HasIndex(b => b.Slug).IsUnique();
        builder.Entity<Collection>().HasIndex(c => c.Slug).IsUnique();
        builder.Entity<Coupon>().HasIndex(c => c.Code).IsUnique();
        builder.Entity<Order>().HasIndex(o => o.OrderNumber).IsUnique();
        builder.Entity<Order>().HasIndex(o => o.UserId);
        builder.Entity<CmsPage>().HasIndex(p => p.Slug).IsUnique();
        builder.Entity<BlogPost>().HasIndex(p => p.Slug).IsUnique();
        builder.Entity<ProductVariant>().HasIndex(v => v.Sku);
        builder.Entity<Invoice>().HasIndex(i => i.InvoiceNumber).IsUnique();
        builder.Entity<UserProfile>().HasIndex(u => u.UserId).IsUnique();
        builder.Entity<ApplicationUser>().HasIndex(u => u.Email);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = DateTime.UtcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = DateTime.UtcNow;
            }
            else if (entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                entry.Entity.IsDeleted = true;
                entry.Entity.UpdatedAt = DateTime.UtcNow;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
