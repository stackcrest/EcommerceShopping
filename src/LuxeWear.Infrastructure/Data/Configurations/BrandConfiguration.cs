using LuxeWear.Domain.Entities.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LuxeWear.Infrastructure.Data.Configurations;

public class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> builder)
    {
        builder.ToTable("Brands");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.Name).HasMaxLength(200).IsRequired();
        builder.Property(b => b.Slug).HasMaxLength(250).IsRequired();
        builder.Property(b => b.WebsiteUrl).HasMaxLength(500);
        builder.Property(b => b.MetaTitle).HasMaxLength(200);
        builder.Property(b => b.MetaDescription).HasMaxLength(500);

        builder.HasIndex(b => b.Slug).IsUnique();
    }
}
