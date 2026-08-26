using LuxeWear.Domain.Entities.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LuxeWear.Infrastructure.Data.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name).HasMaxLength(250).IsRequired();
        builder.Property(p => p.Slug).HasMaxLength(300).IsRequired();
        builder.Property(p => p.Sku).HasMaxLength(100).IsRequired();
        builder.Property(p => p.Barcode).HasMaxLength(100);
        builder.Property(p => p.ShortDescription).HasMaxLength(500);
        builder.Property(p => p.Material).HasMaxLength(200);
        builder.Property(p => p.Gender).HasMaxLength(50);
        builder.Property(p => p.MetaTitle).HasMaxLength(200);
        builder.Property(p => p.MetaDescription).HasMaxLength(500);
        builder.Property(p => p.MetaKeywords).HasMaxLength(300);
        builder.Property(p => p.Tags).HasMaxLength(500);

        builder.Property(p => p.BasePrice).HasPrecision(18, 2);
        builder.Property(p => p.SalePrice).HasPrecision(18, 2);
        builder.Property(p => p.CostPrice).HasPrecision(18, 2);
        builder.Property(p => p.DiscountPercentage).HasPrecision(18, 2);
        builder.Property(p => p.Weight).HasPrecision(18, 2);
        builder.Property(p => p.AverageRating).HasPrecision(3, 2);

        builder.HasIndex(p => p.Sku);
        builder.HasIndex(p => p.Slug);
        builder.HasIndex(p => p.CategoryId);
        builder.HasIndex(p => p.BrandId);

        builder.HasOne(p => p.Brand)
            .WithMany(b => b.Products)
            .HasForeignKey(p => p.BrandId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Collection)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CollectionId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
