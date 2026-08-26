using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Domain.Entities.Catalog;

namespace LuxeWear.Application.Mappings;

public static class ProductMapper
{
    public static string ToSlug(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Guid.NewGuid().ToString("N")[..8];

        var slug = name.Trim().ToLowerInvariant();
        slug = System.Text.RegularExpressions.Regex.Replace(slug, @"[^a-z0-9\s-]", "");
        slug = System.Text.RegularExpressions.Regex.Replace(slug, @"\s+", "-").Trim('-');
        return string.IsNullOrEmpty(slug) ? Guid.NewGuid().ToString("N")[..8] : slug;
    }

    public static decimal GetEffectivePrice(Product product) =>
        product.SalePrice is > 0 and var sale && sale < product.BasePrice ? sale : product.BasePrice;

    public static ProductListDto ToListDto(Product product, string? brandName = null, string? categoryName = null, string? primaryImage = null) =>
        new()
        {
            Id = product.Id,
            Name = product.Name,
            Slug = product.Slug,
            Sku = product.Sku,
            BrandName = brandName ?? product.Brand?.Name,
            CategoryName = categoryName ?? product.Category?.Name,
            BasePrice = product.BasePrice,
            SalePrice = product.SalePrice,
            EffectivePrice = GetEffectivePrice(product),
            StockQuantity = product.StockQuantity,
            IsFeatured = product.IsFeatured,
            IsNewArrival = product.IsNewArrival,
            IsOnSale = product.SalePrice is > 0 && product.SalePrice < product.BasePrice,
            PrimaryImageUrl = primaryImage ?? product.Images?.FirstOrDefault(i => i.IsPrimary)?.ImageUrl
                              ?? product.Images?.OrderBy(i => i.DisplayOrder).FirstOrDefault()?.ImageUrl,
            AverageRating = product.AverageRating,
            ReviewCount = product.ReviewCount
        };

    public static ProductDto ToDto(Product product, string? brandName = null, string? categoryName = null, string? primaryImage = null) =>
        new()
        {
            Id = product.Id,
            Name = product.Name,
            Slug = product.Slug,
            ShortDescription = product.ShortDescription,
            Sku = product.Sku,
            BrandId = product.BrandId,
            BrandName = brandName ?? product.Brand?.Name,
            CategoryId = product.CategoryId,
            CategoryName = categoryName ?? product.Category?.Name,
            BasePrice = product.BasePrice,
            SalePrice = product.SalePrice,
            DiscountPercentage = product.DiscountPercentage,
            StockQuantity = product.StockQuantity,
            IsActive = product.IsActive,
            IsFeatured = product.IsFeatured,
            IsNewArrival = product.IsNewArrival,
            PrimaryImageUrl = primaryImage ?? product.Images?.FirstOrDefault(i => i.IsPrimary)?.ImageUrl
                              ?? product.Images?.OrderBy(i => i.DisplayOrder).FirstOrDefault()?.ImageUrl,
            AverageRating = product.AverageRating,
            ReviewCount = product.ReviewCount
        };

    public static ProductDetailDto ToDetailDto(Product product) =>
        new()
        {
            Id = product.Id,
            Name = product.Name,
            Slug = product.Slug,
            ShortDescription = product.ShortDescription,
            Description = product.Description,
            Features = product.Features,
            Specifications = product.Specifications,
            Sku = product.Sku,
            BrandId = product.BrandId,
            BrandName = product.Brand?.Name,
            CategoryId = product.CategoryId,
            CategoryName = product.Category?.Name,
            CollectionId = product.CollectionId,
            CollectionName = product.Collection?.Name,
            BasePrice = product.BasePrice,
            SalePrice = product.SalePrice,
            DiscountPercentage = product.DiscountPercentage,
            StockQuantity = product.StockQuantity,
            IsActive = product.IsActive,
            IsFeatured = product.IsFeatured,
            IsNewArrival = product.IsNewArrival,
            Material = product.Material,
            CareInstructions = product.CareInstructions,
            Gender = product.Gender,
            MetaTitle = product.MetaTitle,
            MetaDescription = product.MetaDescription,
            PrimaryImageUrl = product.Images?.FirstOrDefault(i => i.IsPrimary)?.ImageUrl
                              ?? product.Images?.OrderBy(i => i.DisplayOrder).FirstOrDefault()?.ImageUrl,
            AverageRating = product.AverageRating,
            ReviewCount = product.ReviewCount,
            Variants = product.Variants?.Select(ToVariantDto).ToList() ?? new(),
            Images = product.Images?.OrderBy(i => i.DisplayOrder).Select(ToImageDto).ToList() ?? new(),
            Reviews = product.Reviews?.Where(r => r.IsApproved).Select(ToReviewDto).ToList() ?? new()
        };

    public static ProductVariantDto ToVariantDto(ProductVariant v) =>
        new()
        {
            Id = v.Id,
            ProductId = v.ProductId,
            Sku = v.Sku,
            Size = v.Size,
            Color = v.Color,
            ColorHex = v.ColorHex,
            StockQuantity = v.StockQuantity,
            PriceAdjustment = v.PriceAdjustment,
            ImageUrl = v.ImageUrl,
            IsActive = v.IsActive
        };

    public static ProductImageDto ToImageDto(ProductImage i) =>
        new()
        {
            Id = i.Id,
            ProductId = i.ProductId,
            ImageUrl = i.ImageUrl,
            AltText = i.AltText,
            DisplayOrder = i.DisplayOrder,
            IsPrimary = i.IsPrimary,
            ColorVariant = i.ColorVariant
        };

    public static ProductReviewDto ToReviewDto(ProductReview r) =>
        new()
        {
            Id = r.Id,
            ProductId = r.ProductId,
            UserId = r.UserId,
            Rating = r.Rating,
            Title = r.Title,
            Comment = r.Comment,
            ImageUrls = r.ImageUrls,
            IsApproved = r.IsApproved,
            IsRecommended = r.IsRecommended,
            AdminReply = r.AdminReply,
            CreatedAt = r.CreatedAt
        };

    public static Product ToEntity(ProductCreateDto dto)
    {
        var sale = dto.SalePrice;
        var discount = sale is > 0 && sale < dto.BasePrice
            ? Math.Round((dto.BasePrice - sale.Value) / dto.BasePrice * 100m, 2)
            : 0m;

        return new Product
        {
            Name = dto.Name.Trim(),
            Slug = string.IsNullOrWhiteSpace(dto.Slug) ? ToSlug(dto.Name) : dto.Slug.Trim().ToLowerInvariant(),
            ShortDescription = dto.ShortDescription,
            Description = dto.Description,
            Features = dto.Features,
            Specifications = dto.Specifications,
            Sku = dto.Sku.Trim(),
            Barcode = dto.Barcode,
            BrandId = dto.BrandId,
            CategoryId = dto.CategoryId,
            CollectionId = dto.CollectionId,
            BasePrice = dto.BasePrice,
            SalePrice = dto.SalePrice,
            CostPrice = dto.CostPrice,
            DiscountPercentage = discount,
            StockQuantity = dto.StockQuantity,
            LowStockThreshold = dto.LowStockThreshold,
            Weight = dto.Weight,
            Material = dto.Material,
            CareInstructions = dto.CareInstructions,
            Gender = dto.Gender,
            IsActive = dto.IsActive,
            IsFeatured = dto.IsFeatured,
            IsNewArrival = dto.IsNewArrival,
            IsTrending = dto.IsTrending,
            MetaTitle = dto.MetaTitle,
            MetaDescription = dto.MetaDescription,
            MetaKeywords = dto.MetaKeywords,
            Tags = dto.Tags
        };
    }

    public static void ApplyUpdate(Product entity, ProductUpdateDto dto)
    {
        entity.Name = dto.Name.Trim();
        entity.Slug = string.IsNullOrWhiteSpace(dto.Slug) ? ToSlug(dto.Name) : dto.Slug.Trim().ToLowerInvariant();
        entity.ShortDescription = dto.ShortDescription;
        entity.Description = dto.Description;
        entity.Features = dto.Features;
        entity.Specifications = dto.Specifications;
        entity.Sku = dto.Sku.Trim();
        entity.Barcode = dto.Barcode;
        entity.BrandId = dto.BrandId;
        entity.CategoryId = dto.CategoryId;
        entity.CollectionId = dto.CollectionId;
        entity.BasePrice = dto.BasePrice;
        entity.SalePrice = dto.SalePrice;
        entity.CostPrice = dto.CostPrice;
        entity.DiscountPercentage = dto.SalePrice is > 0 && dto.SalePrice < dto.BasePrice
            ? Math.Round((dto.BasePrice - dto.SalePrice.Value) / dto.BasePrice * 100m, 2)
            : 0m;
        entity.StockQuantity = dto.StockQuantity;
        entity.LowStockThreshold = dto.LowStockThreshold;
        entity.Weight = dto.Weight;
        entity.Material = dto.Material;
        entity.CareInstructions = dto.CareInstructions;
        entity.Gender = dto.Gender;
        entity.IsActive = dto.IsActive;
        entity.IsFeatured = dto.IsFeatured;
        entity.IsNewArrival = dto.IsNewArrival;
        entity.IsTrending = dto.IsTrending;
        entity.MetaTitle = dto.MetaTitle;
        entity.MetaDescription = dto.MetaDescription;
        entity.MetaKeywords = dto.MetaKeywords;
        entity.Tags = dto.Tags;
        entity.UpdatedAt = DateTime.UtcNow;
    }

    public static CategoryDto ToCategoryDto(Category c) =>
        new()
        {
            Id = c.Id,
            Name = c.Name,
            Slug = c.Slug,
            Description = c.Description,
            ImageUrl = c.ImageUrl,
            BannerUrl = c.BannerUrl,
            ParentCategoryId = c.ParentCategoryId,
            DisplayOrder = c.DisplayOrder,
            IsActive = c.IsActive,
            IsFeatured = c.IsFeatured
        };

    public static BrandDto ToBrandDto(Brand b) =>
        new()
        {
            Id = b.Id,
            Name = b.Name,
            Slug = b.Slug,
            Description = b.Description,
            LogoUrl = b.LogoUrl,
            BannerUrl = b.BannerUrl,
            WebsiteUrl = b.WebsiteUrl,
            IsFeatured = b.IsFeatured,
            IsActive = b.IsActive,
            DisplayOrder = b.DisplayOrder
        };

    public static CollectionDto ToCollectionDto(Collection c) =>
        new()
        {
            Id = c.Id,
            Name = c.Name,
            Slug = c.Slug,
            Description = c.Description,
            ImageUrl = c.ImageUrl,
            BannerUrl = c.BannerUrl,
            StartDate = c.StartDate,
            EndDate = c.EndDate,
            IsActive = c.IsActive,
            IsFeatured = c.IsFeatured
        };
}
