using LuxeWear.Domain.Entities.Catalog;
using LuxeWear.Domain.Entities.Cms;
using LuxeWear.Domain.Entities.Finance;
using LuxeWear.Domain.Entities.Identity;
using LuxeWear.Domain.Entities.Marketing;
using LuxeWear.Domain.Entities.Orders;
using LuxeWear.Domain.Entities.Shopping;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LuxeWear.Infrastructure.Data.Configurations;

public class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> builder)
    {
        builder.Property(v => v.Sku).HasMaxLength(100).IsRequired();
        builder.Property(v => v.Size).HasMaxLength(50);
        builder.Property(v => v.Color).HasMaxLength(50);
        builder.Property(v => v.ColorHex).HasMaxLength(20);
        builder.Property(v => v.PriceAdjustment).HasPrecision(18, 2);
        builder.HasIndex(v => v.Sku);

        builder.HasOne(v => v.Product)
            .WithMany(p => p.Variants)
            .HasForeignKey(v => v.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
{
    public void Configure(EntityTypeBuilder<ProductImage> builder)
    {
        builder.HasOne(i => i.Product)
            .WithMany(p => p.Images)
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ProductVideoConfiguration : IEntityTypeConfiguration<ProductVideo>
{
    public void Configure(EntityTypeBuilder<ProductVideo> builder)
    {
        builder.HasOne(v => v.Product)
            .WithMany(p => p.Videos)
            .HasForeignKey(v => v.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ProductReviewConfiguration : IEntityTypeConfiguration<ProductReview>
{
    public void Configure(EntityTypeBuilder<ProductReview> builder)
    {
        builder.HasOne(r => r.Product)
            .WithMany(p => p.Reviews)
            .HasForeignKey(r => r.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class RelatedProductConfiguration : IEntityTypeConfiguration<RelatedProduct>
{
    public void Configure(EntityTypeBuilder<RelatedProduct> builder)
    {
        builder.HasOne(r => r.Product)
            .WithMany(p => p.RelatedProducts)
            .HasForeignKey(r => r.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.Related)
            .WithMany()
            .HasForeignKey(r => r.RelatedProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ProductProductTagConfiguration : IEntityTypeConfiguration<ProductProductTag>
{
    public void Configure(EntityTypeBuilder<ProductProductTag> builder)
    {
        builder.HasIndex(x => new { x.ProductId, x.ProductTagId }).IsUnique();

        builder.HasOne(x => x.Product)
            .WithMany(p => p.ProductTags)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ProductTag)
            .WithMany(t => t.ProductTags)
            .HasForeignKey(x => x.ProductTagId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.Property(i => i.UnitPrice).HasPrecision(18, 2);
        builder.Property(i => i.DiscountAmount).HasPrecision(18, 2);
        builder.Property(i => i.TaxAmount).HasPrecision(18, 2);
        builder.Property(i => i.TotalPrice).HasPrecision(18, 2);
        builder.Property(i => i.ProductName).HasMaxLength(250).IsRequired();
        builder.Property(i => i.Sku).HasMaxLength(100).IsRequired();

        builder.HasOne(i => i.Product)
            .WithMany()
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.ProductVariant)
            .WithMany()
            .HasForeignKey(i => i.ProductVariantId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.Property(p => p.Amount).HasPrecision(18, 2);
    }
}

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.Property(i => i.InvoiceNumber).HasMaxLength(50).IsRequired();
        builder.Property(i => i.SubTotal).HasPrecision(18, 2);
        builder.Property(i => i.TaxTotal).HasPrecision(18, 2);
        builder.Property(i => i.ShippingTotal).HasPrecision(18, 2);
        builder.Property(i => i.DiscountTotal).HasPrecision(18, 2);
        builder.Property(i => i.GrandTotal).HasPrecision(18, 2);
        builder.HasIndex(i => i.InvoiceNumber).IsUnique();
    }
}

public class RefundConfiguration : IEntityTypeConfiguration<Refund>
{
    public void Configure(EntityTypeBuilder<Refund> builder)
    {
        builder.Property(r => r.Amount).HasPrecision(18, 2);

        builder.HasOne(r => r.ReturnRequest)
            .WithMany(rr => rr.Refunds)
            .HasForeignKey(r => r.ReturnRequestId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class ReturnRequestConfiguration : IEntityTypeConfiguration<ReturnRequest>
{
    public void Configure(EntityTypeBuilder<ReturnRequest> builder)
    {
        builder.Property(r => r.RefundAmount).HasPrecision(18, 2);

        builder.HasOne(r => r.OrderItem)
            .WithMany()
            .HasForeignKey(r => r.OrderItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> builder)
    {
        builder.HasMany(s => s.TrackingHistory)
            .WithOne(t => t.Shipment)
            .HasForeignKey(t => t.ShipmentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.Property(i => i.UnitPrice).HasPrecision(18, 2);

        builder.HasOne(i => i.ShoppingCart)
            .WithMany(c => c.Items)
            .HasForeignKey(i => i.ShoppingCartId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.Product)
            .WithMany()
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class WishlistItemConfiguration : IEntityTypeConfiguration<WishlistItem>
{
    public void Configure(EntityTypeBuilder<WishlistItem> builder)
    {
        builder.HasOne(i => i.Wishlist)
            .WithMany(w => w.Items)
            .HasForeignKey(i => i.WishlistId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.Product)
            .WithMany()
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class CouponUsageConfiguration : IEntityTypeConfiguration<CouponUsage>
{
    public void Configure(EntityTypeBuilder<CouponUsage> builder)
    {
        builder.Property(u => u.DiscountApplied).HasPrecision(18, 2);
    }
}

public class PromotionProductConfiguration : IEntityTypeConfiguration<PromotionProduct>
{
    public void Configure(EntityTypeBuilder<PromotionProduct> builder)
    {
        builder.Property(p => p.SpecialPrice).HasPrecision(18, 2);

        builder.HasOne(p => p.Promotion)
            .WithMany(pr => pr.Products)
            .HasForeignKey(p => p.PromotionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.Product)
            .WithMany()
            .HasForeignKey(p => p.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class PromotionConfiguration : IEntityTypeConfiguration<Promotion>
{
    public void Configure(EntityTypeBuilder<Promotion> builder)
    {
        builder.Property(p => p.DiscountPercentage).HasPrecision(18, 2);
        builder.HasIndex(p => p.Slug).IsUnique();
    }
}

public class CommissionRuleConfiguration : IEntityTypeConfiguration<CommissionRule>
{
    public void Configure(EntityTypeBuilder<CommissionRule> builder)
    {
        builder.Property(c => c.Percentage).HasPrecision(18, 2);
        builder.Property(c => c.FixedAmount).HasPrecision(18, 2);
    }
}

public class CommissionTransactionConfiguration : IEntityTypeConfiguration<CommissionTransaction>
{
    public void Configure(EntityTypeBuilder<CommissionTransaction> builder)
    {
        builder.Property(c => c.Amount).HasPrecision(18, 2);
        builder.Property(c => c.Percentage).HasPrecision(18, 2);
    }
}

public class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
{
    public void Configure(EntityTypeBuilder<MenuItem> builder)
    {
        builder.HasOne(m => m.Menu)
            .WithMany(menu => menu.Items)
            .HasForeignKey(m => m.MenuId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(m => m.ParentMenuItem)
            .WithMany(m => m.Children)
            .HasForeignKey(m => m.ParentMenuItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SliderItemConfiguration : IEntityTypeConfiguration<SliderItem>
{
    public void Configure(EntityTypeBuilder<SliderItem> builder)
    {
        builder.HasOne(i => i.Slider)
            .WithMany(s => s.Items)
            .HasForeignKey(i => i.SliderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        builder.Property(u => u.UserId).HasMaxLength(450).IsRequired();
        builder.HasIndex(u => u.UserId).IsUnique();
        builder.HasAlternateKey(u => u.UserId);

        builder.HasMany(u => u.Addresses)
            .WithOne(a => a.UserProfile)
            .HasForeignKey(a => a.UserId)
            .HasPrincipalKey(u => u.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(u => u.FavouriteBrands)
            .WithOne(f => f.UserProfile)
            .HasForeignKey(f => f.UserId)
            .HasPrincipalKey(u => u.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class FavouriteBrandConfiguration : IEntityTypeConfiguration<FavouriteBrand>
{
    public void Configure(EntityTypeBuilder<FavouriteBrand> builder)
    {
        builder.HasOne(f => f.Brand)
            .WithMany()
            .HasForeignKey(f => f.BrandId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.HasOne(rp => rp.Permission)
            .WithMany(p => p.RolePermissions)
            .HasForeignKey(rp => rp.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(rp => new { rp.RoleId, rp.PermissionId }).IsUnique();
    }
}

public class CollectionConfiguration : IEntityTypeConfiguration<Collection>
{
    public void Configure(EntityTypeBuilder<Collection> builder)
    {
        builder.Property(c => c.Name).HasMaxLength(200).IsRequired();
        builder.Property(c => c.Slug).HasMaxLength(250).IsRequired();
        builder.HasIndex(c => c.Slug).IsUnique();
    }
}

public class CmsPageConfiguration : IEntityTypeConfiguration<CmsPage>
{
    public void Configure(EntityTypeBuilder<CmsPage> builder)
    {
        builder.Property(p => p.Title).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Slug).HasMaxLength(250).IsRequired();
        builder.HasIndex(p => p.Slug).IsUnique();
    }
}

public class ThemeSettingConfiguration : IEntityTypeConfiguration<ThemeSetting>
{
    public void Configure(EntityTypeBuilder<ThemeSetting> builder)
    {
        builder.Property(t => t.Key).HasMaxLength(100).IsRequired();
        builder.HasIndex(t => t.Key).IsUnique();
    }
}

public class WebsiteSettingConfiguration : IEntityTypeConfiguration<WebsiteSetting>
{
    public void Configure(EntityTypeBuilder<WebsiteSetting> builder)
    {
        builder.Property(w => w.Key).HasMaxLength(100).IsRequired();
        builder.HasIndex(w => w.Key).IsUnique();
    }
}
