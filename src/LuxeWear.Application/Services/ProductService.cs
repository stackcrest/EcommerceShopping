using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.Interfaces;
using LuxeWear.Application.Mappings;
using LuxeWear.Domain.Entities.Catalog;
using LuxeWear.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace LuxeWear.Application.Services;

public class ProductService : IProductService
{
    private readonly IRepository<Product> _products;
    private readonly IRepository<ProductVariant> _variants;
    private readonly IRepository<ProductImage> _images;
    private readonly IRepository<RelatedProduct> _related;
    private readonly IRepository<Brand> _brands;
    private readonly IRepository<Category> _categories;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ProductService> _logger;

    public ProductService(
        IRepository<Product> products,
        IRepository<ProductVariant> variants,
        IRepository<ProductImage> images,
        IRepository<RelatedProduct> related,
        IRepository<Brand> brands,
        IRepository<Category> categories,
        IUnitOfWork unitOfWork,
        ILogger<ProductService> logger)
    {
        _products = products;
        _variants = variants;
        _images = images;
        _related = related;
        _brands = brands;
        _categories = categories;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<PagedResult<ProductListDto>>> GetFilteredAsync(ProductFilterDto filter, CancellationToken cancellationToken = default)
    {
        filter.Page = filter.Page < 1 ? 1 : filter.Page;
        filter.PageSize = filter.PageSize is < 1 or > 100 ? 20 : filter.PageSize;

        var query = _products.Query().Where(p => !p.IsDeleted && p.IsActive);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLowerInvariant();
            query = query.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Sku.ToLower().Contains(term) ||
                (p.ShortDescription != null && p.ShortDescription.ToLower().Contains(term)) ||
                (p.Tags != null && p.Tags.ToLower().Contains(term)));
        }

        if (filter.CategoryId.HasValue)
            query = query.Where(p => p.CategoryId == filter.CategoryId.Value);

        if (filter.CollectionId.HasValue)
            query = query.Where(p => p.CollectionId == filter.CollectionId.Value);

        if (filter.BrandId.HasValue)
            query = query.Where(p => p.BrandId == filter.BrandId.Value);

        if (filter.MinPrice.HasValue)
            query = query.Where(p => (p.SalePrice ?? p.BasePrice) >= filter.MinPrice.Value);

        if (filter.MaxPrice.HasValue)
            query = query.Where(p => (p.SalePrice ?? p.BasePrice) <= filter.MaxPrice.Value);

        if (filter.IsFeatured == true)
            query = query.Where(p => p.IsFeatured);

        if (filter.IsNewArrival == true)
            query = query.Where(p => p.IsNewArrival);

        if (filter.IsOnSale == true)
            query = query.Where(p => p.SalePrice != null && p.SalePrice > 0 && p.SalePrice < p.BasePrice);

        if (!string.IsNullOrWhiteSpace(filter.Size) || !string.IsNullOrWhiteSpace(filter.Color))
        {
            var size = filter.Size?.Trim().ToLowerInvariant();
            var color = filter.Color?.Trim().ToLowerInvariant();
            var variantQuery = _variants.Query().Where(v => v.IsActive && !v.IsDeleted);

            if (!string.IsNullOrEmpty(size))
                variantQuery = variantQuery.Where(v => v.Size != null && v.Size.ToLower() == size);
            if (!string.IsNullOrEmpty(color))
                variantQuery = variantQuery.Where(v => v.Color != null && v.Color.ToLower() == color);

            var productIds = variantQuery.Select(v => v.ProductId).Distinct();
            query = query.Where(p => productIds.Contains(p.Id));
        }

        query = (filter.SortBy?.ToLowerInvariant()) switch
        {
            "price_asc" => query.OrderBy(p => p.SalePrice ?? p.BasePrice),
            "price_desc" => query.OrderByDescending(p => p.SalePrice ?? p.BasePrice),
            "newest" => query.OrderByDescending(p => p.CreatedAt),
            "rating" => query.OrderByDescending(p => p.AverageRating),
            "popular" => query.OrderByDescending(p => p.ViewCount),
            "name" => query.OrderBy(p => p.Name),
            _ => query.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.CreatedAt)
        };

        var total = query.Count();
        var products = query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToList();

        var brandIds = products.Select(p => p.BrandId).Distinct().ToList();
        var categoryIds = products.Select(p => p.CategoryId).Distinct().ToList();
        var productIdsList = products.Select(p => p.Id).ToList();

        var brands = (await _brands.FindAsync(b => brandIds.Contains(b.Id), cancellationToken))
            .ToDictionary(b => b.Id, b => b.Name);
        var categories = (await _categories.FindAsync(c => categoryIds.Contains(c.Id), cancellationToken))
            .ToDictionary(c => c.Id, c => c.Name);
        var images = (await _images.FindAsync(i => productIdsList.Contains(i.ProductId) && !i.IsDeleted, cancellationToken))
            .GroupBy(i => i.ProductId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.DisplayOrder).First().ImageUrl);

        var items = products.Select(p => ProductMapper.ToListDto(
            p,
            brands.GetValueOrDefault(p.BrandId),
            categories.GetValueOrDefault(p.CategoryId),
            images.GetValueOrDefault(p.Id))).ToList();

        return Result<PagedResult<ProductListDto>>.Ok(PagedResult<ProductListDto>.Create(items, total, filter.Page, filter.PageSize));
    }

    public async Task<Result<ProductDetailDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await LoadDetailAsync(id, cancellationToken);
        if (product is null)
            return Result<ProductDetailDto>.Failure("Product not found.");

        product.ViewCount++;
        product.UpdatedAt = DateTime.UtcNow;
        _products.Update(product);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var detail = ProductMapper.ToDetailDto(product);
        var related = await GetRelatedAsync(id, 8, cancellationToken);
        if (related.Success && related.Data is not null)
            detail.RelatedProducts = related.Data.ToList();

        return Result<ProductDetailDto>.Ok(detail);
    }

    public async Task<Result<ProductDetailDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return Result<ProductDetailDto>.Failure("Slug is required.");

        var normalized = slug.Trim().ToLowerInvariant();
        var match = (await _products.FindAsync(p => p.Slug == normalized && !p.IsDeleted, cancellationToken)).FirstOrDefault();
        if (match is null)
            return Result<ProductDetailDto>.Failure("Product not found.");

        return await GetByIdAsync(match.Id, cancellationToken);
    }

    public async Task<Result<ProductDto>> CreateAsync(ProductCreateDto dto, CancellationToken cancellationToken = default)
    {
        if (!await _brands.ExistsAsync(b => b.Id == dto.BrandId && !b.IsDeleted, cancellationToken))
            return Result<ProductDto>.Failure("Brand not found.");
        if (!await _categories.ExistsAsync(c => c.Id == dto.CategoryId && !c.IsDeleted, cancellationToken))
            return Result<ProductDto>.Failure("Category not found.");
        if (await _products.ExistsAsync(p => p.Sku == dto.Sku.Trim() && !p.IsDeleted, cancellationToken))
            return Result<ProductDto>.Failure("SKU already exists.");

        var entity = ProductMapper.ToEntity(dto);
        await _products.AddAsync(entity, cancellationToken);

        if (dto.Variants is { Count: > 0 })
        {
            foreach (var v in dto.Variants)
            {
                await _variants.AddAsync(new ProductVariant
                {
                    ProductId = entity.Id,
                    Sku = string.IsNullOrWhiteSpace(v.Sku) ? $"{entity.Sku}-{v.Size}-{v.Color}" : v.Sku,
                    Size = v.Size,
                    Color = v.Color,
                    ColorHex = v.ColorHex,
                    StockQuantity = v.StockQuantity,
                    PriceAdjustment = v.PriceAdjustment,
                    ImageUrl = v.ImageUrl,
                    IsActive = v.IsActive
                }, cancellationToken);
            }
        }

        if (dto.Images is { Count: > 0 })
        {
            foreach (var img in dto.Images)
            {
                await _images.AddAsync(new ProductImage
                {
                    ProductId = entity.Id,
                    ImageUrl = img.ImageUrl,
                    AltText = img.AltText,
                    DisplayOrder = img.DisplayOrder,
                    IsPrimary = img.IsPrimary,
                    ColorVariant = img.ColorVariant
                }, cancellationToken);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Created product {ProductId} SKU {Sku}", entity.Id, entity.Sku);
        return Result<ProductDto>.Ok(ProductMapper.ToDto(entity), "Product created.");
    }

    public async Task<Result<ProductDto>> UpdateAsync(ProductUpdateDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _products.GetByIdAsync(dto.Id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result<ProductDto>.Failure("Product not found.");

        if (await _products.ExistsAsync(p => p.Sku == dto.Sku.Trim() && p.Id != dto.Id && !p.IsDeleted, cancellationToken))
            return Result<ProductDto>.Failure("SKU already exists.");

        ProductMapper.ApplyUpdate(entity, dto);
        _products.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<ProductDto>.Ok(ProductMapper.ToDto(entity), "Product updated.");
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _products.GetByIdAsync(id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result.Failure("Product not found.");

        entity.IsDeleted = true;
        entity.IsActive = false;
        entity.UpdatedAt = DateTime.UtcNow;
        _products.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok("Product deleted.");
    }

    public async Task<Result<IReadOnlyList<ProductListDto>>> GetRelatedAsync(Guid productId, int take = 8, CancellationToken cancellationToken = default)
    {
        var product = await _products.GetByIdAsync(productId, cancellationToken);
        if (product is null || product.IsDeleted)
            return Result<IReadOnlyList<ProductListDto>>.Failure("Product not found.");

        var relatedIds = (await _related.FindAsync(r => r.ProductId == productId && !r.IsDeleted, cancellationToken))
            .Select(r => r.RelatedProductId)
            .ToList();

        List<Product> related;
        if (relatedIds.Count > 0)
        {
            related = (await _products.FindAsync(p => relatedIds.Contains(p.Id) && p.IsActive && !p.IsDeleted, cancellationToken))
                .Take(take)
                .ToList();
        }
        else
        {
            related = _products.Query()
                .Where(p => p.Id != productId && !p.IsDeleted && p.IsActive &&
                            (p.CategoryId == product.CategoryId || p.BrandId == product.BrandId))
                .OrderByDescending(p => p.AverageRating)
                .ThenByDescending(p => p.ViewCount)
                .Take(take)
                .ToList();
        }

        return Result<IReadOnlyList<ProductListDto>>.Ok(related.Select(p => ProductMapper.ToListDto(p)).ToList());
    }

    public async Task<Result<bool>> CheckStockAsync(Guid productId, Guid? variantId, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
            return Result<bool>.Failure("Quantity must be greater than zero.");

        if (variantId.HasValue)
        {
            var variant = await _variants.GetByIdAsync(variantId.Value, cancellationToken);
            if (variant is null || variant.IsDeleted || !variant.IsActive || variant.ProductId != productId)
                return Result<bool>.Failure("Variant not found.");
            return Result<bool>.Ok(variant.StockQuantity >= quantity);
        }

        var product = await _products.GetByIdAsync(productId, cancellationToken);
        if (product is null || product.IsDeleted || !product.IsActive)
            return Result<bool>.Failure("Product not found.");

        return Result<bool>.Ok(product.StockQuantity >= quantity);
    }

    private async Task<Product?> LoadDetailAsync(Guid id, CancellationToken cancellationToken)
    {
        var product = await _products.GetByIdAsync(id, cancellationToken);
        if (product is null || product.IsDeleted)
            return null;

        product.Variants = (await _variants.FindAsync(v => v.ProductId == id && !v.IsDeleted, cancellationToken)).ToList();
        product.Images = (await _images.FindAsync(i => i.ProductId == id && !i.IsDeleted, cancellationToken)).ToList();
        product.Brand = await _brands.GetByIdAsync(product.BrandId, cancellationToken);
        product.Category = await _categories.GetByIdAsync(product.CategoryId, cancellationToken);
        return product;
    }
}
