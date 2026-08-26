using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.Interfaces;
using LuxeWear.Application.Mappings;
using LuxeWear.Domain.Entities.Catalog;
using LuxeWear.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace LuxeWear.Application.Services;

public class CategoryService : ICategoryService
{
    private readonly IRepository<Category> _categories;
    private readonly IRepository<Product> _products;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CategoryService> _logger;

    public CategoryService(
        IRepository<Category> categories,
        IRepository<Product> products,
        IUnitOfWork unitOfWork,
        ILogger<CategoryService> logger)
    {
        _categories = categories;
        _products = products;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<CategoryDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = (await _categories.FindAsync(c => !c.IsDeleted, cancellationToken))
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .Select(ProductMapper.ToCategoryDto)
            .ToList();
        return Result<IReadOnlyList<CategoryDto>>.Ok(items);
    }

    public async Task<Result<IReadOnlyList<CategoryTreeDto>>> GetTreeAsync(CancellationToken cancellationToken = default)
    {
        var all = (await _categories.FindAsync(c => !c.IsDeleted && c.IsActive, cancellationToken)).ToList();
        var lookup = all.ToDictionary(c => c.Id, c => new CategoryTreeDto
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
        });

        var roots = new List<CategoryTreeDto>();
        foreach (var node in lookup.Values.OrderBy(n => n.DisplayOrder).ThenBy(n => n.Name))
        {
            if (node.ParentCategoryId is Guid parentId && lookup.TryGetValue(parentId, out var parent))
                parent.Children.Add(node);
            else
                roots.Add(node);
        }

        return Result<IReadOnlyList<CategoryTreeDto>>.Ok(roots);
    }

    public async Task<Result<CategoryDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _categories.GetByIdAsync(id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result<CategoryDto>.Failure("Category not found.");
        return Result<CategoryDto>.Ok(ProductMapper.ToCategoryDto(entity));
    }

    public async Task<Result<CategoryDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        var entity = (await _categories.FindAsync(c => c.Slug == normalized && !c.IsDeleted, cancellationToken)).FirstOrDefault();
        if (entity is null)
            return Result<CategoryDto>.Failure("Category not found.");
        return Result<CategoryDto>.Ok(ProductMapper.ToCategoryDto(entity));
    }

    public async Task<Result<CategoryDto>> CreateAsync(CategoryDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.ParentCategoryId.HasValue &&
            !await _categories.ExistsAsync(c => c.Id == dto.ParentCategoryId && !c.IsDeleted, cancellationToken))
            return Result<CategoryDto>.Failure("Parent category not found.");

        var slug = string.IsNullOrWhiteSpace(dto.Slug) ? ProductMapper.ToSlug(dto.Name) : dto.Slug.Trim().ToLowerInvariant();
        if (await _categories.ExistsAsync(c => c.Slug == slug && !c.IsDeleted, cancellationToken))
            return Result<CategoryDto>.Failure("Category slug already exists.");

        var entity = new Category
        {
            Name = dto.Name.Trim(),
            Slug = slug,
            Description = dto.Description,
            ImageUrl = dto.ImageUrl,
            BannerUrl = dto.BannerUrl,
            ParentCategoryId = dto.ParentCategoryId,
            DisplayOrder = dto.DisplayOrder,
            IsActive = dto.IsActive,
            IsFeatured = dto.IsFeatured
        };

        await _categories.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Created category {CategoryId}", entity.Id);
        return Result<CategoryDto>.Ok(ProductMapper.ToCategoryDto(entity), "Category created.");
    }

    public async Task<Result<CategoryDto>> UpdateAsync(CategoryDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _categories.GetByIdAsync(dto.Id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result<CategoryDto>.Failure("Category not found.");

        if (dto.ParentCategoryId == dto.Id)
            return Result<CategoryDto>.Failure("Category cannot be its own parent.");

        if (dto.ParentCategoryId.HasValue && IsDescendant(dto.Id, dto.ParentCategoryId.Value))
            return Result<CategoryDto>.Failure("Cannot set a descendant as parent (circular reference).");

        var slug = string.IsNullOrWhiteSpace(dto.Slug) ? ProductMapper.ToSlug(dto.Name) : dto.Slug.Trim().ToLowerInvariant();
        if (await _categories.ExistsAsync(c => c.Slug == slug && c.Id != dto.Id && !c.IsDeleted, cancellationToken))
            return Result<CategoryDto>.Failure("Category slug already exists.");

        entity.Name = dto.Name.Trim();
        entity.Slug = slug;
        entity.Description = dto.Description;
        entity.ImageUrl = dto.ImageUrl;
        entity.BannerUrl = dto.BannerUrl;
        entity.ParentCategoryId = dto.ParentCategoryId;
        entity.DisplayOrder = dto.DisplayOrder;
        entity.IsActive = dto.IsActive;
        entity.IsFeatured = dto.IsFeatured;
        entity.UpdatedAt = DateTime.UtcNow;

        _categories.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<CategoryDto>.Ok(ProductMapper.ToCategoryDto(entity), "Category updated.");
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _categories.GetByIdAsync(id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result.Failure("Category not found.");

        if (await _categories.ExistsAsync(c => c.ParentCategoryId == id && !c.IsDeleted, cancellationToken))
            return Result.Failure("Cannot delete category with child categories.");

        if (await _products.ExistsAsync(p => p.CategoryId == id && !p.IsDeleted, cancellationToken))
            return Result.Failure("Cannot delete category that has products.");

        entity.IsDeleted = true;
        entity.IsActive = false;
        entity.UpdatedAt = DateTime.UtcNow;
        _categories.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok("Category deleted.");
    }

    private bool IsDescendant(Guid ancestorId, Guid candidateParentId)
    {
        var currentId = candidateParentId;
        var guard = 0;
        while (guard++ < 50)
        {
            var current = _categories.Query().FirstOrDefault(c => c.Id == currentId && !c.IsDeleted);
            if (current is null)
                return false;
            if (current.ParentCategoryId == ancestorId)
                return true;
            if (!current.ParentCategoryId.HasValue)
                return false;
            currentId = current.ParentCategoryId.Value;
        }
        return false;
    }
}

public class BrandService : IBrandService
{
    private readonly IRepository<Brand> _brands;
    private readonly IRepository<Product> _products;
    private readonly IUnitOfWork _unitOfWork;

    public BrandService(IRepository<Brand> brands, IRepository<Product> products, IUnitOfWork unitOfWork)
    {
        _brands = brands;
        _products = products;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<IReadOnlyList<BrandDto>>> GetAllAsync(bool activeOnly = true, CancellationToken cancellationToken = default)
    {
        var items = (await _brands.FindAsync(b => !b.IsDeleted && (!activeOnly || b.IsActive), cancellationToken))
            .OrderBy(b => b.DisplayOrder)
            .ThenBy(b => b.Name)
            .Select(ProductMapper.ToBrandDto)
            .ToList();
        return Result<IReadOnlyList<BrandDto>>.Ok(items);
    }

    public async Task<Result<IReadOnlyList<BrandDto>>> GetFeaturedAsync(CancellationToken cancellationToken = default)
    {
        var items = (await _brands.FindAsync(b => !b.IsDeleted && b.IsActive && b.IsFeatured, cancellationToken))
            .OrderBy(b => b.DisplayOrder)
            .Select(ProductMapper.ToBrandDto)
            .ToList();
        return Result<IReadOnlyList<BrandDto>>.Ok(items);
    }

    public async Task<Result<BrandDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _brands.GetByIdAsync(id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result<BrandDto>.Failure("Brand not found.");
        return Result<BrandDto>.Ok(ProductMapper.ToBrandDto(entity));
    }

    public async Task<Result<BrandDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        var entity = (await _brands.FindAsync(b => b.Slug == normalized && !b.IsDeleted, cancellationToken)).FirstOrDefault();
        if (entity is null)
            return Result<BrandDto>.Failure("Brand not found.");
        return Result<BrandDto>.Ok(ProductMapper.ToBrandDto(entity));
    }

    public async Task<Result<BrandDto>> CreateAsync(BrandDto dto, CancellationToken cancellationToken = default)
    {
        var slug = string.IsNullOrWhiteSpace(dto.Slug) ? ProductMapper.ToSlug(dto.Name) : dto.Slug.Trim().ToLowerInvariant();
        if (await _brands.ExistsAsync(b => b.Slug == slug && !b.IsDeleted, cancellationToken))
            return Result<BrandDto>.Failure("Brand slug already exists.");

        var entity = new Brand
        {
            Name = dto.Name.Trim(),
            Slug = slug,
            Description = dto.Description,
            LogoUrl = dto.LogoUrl,
            BannerUrl = dto.BannerUrl,
            WebsiteUrl = dto.WebsiteUrl,
            IsFeatured = dto.IsFeatured,
            IsActive = dto.IsActive,
            DisplayOrder = dto.DisplayOrder
        };

        await _brands.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<BrandDto>.Ok(ProductMapper.ToBrandDto(entity), "Brand created.");
    }

    public async Task<Result<BrandDto>> UpdateAsync(BrandDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _brands.GetByIdAsync(dto.Id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result<BrandDto>.Failure("Brand not found.");

        var slug = string.IsNullOrWhiteSpace(dto.Slug) ? ProductMapper.ToSlug(dto.Name) : dto.Slug.Trim().ToLowerInvariant();
        if (await _brands.ExistsAsync(b => b.Slug == slug && b.Id != dto.Id && !b.IsDeleted, cancellationToken))
            return Result<BrandDto>.Failure("Brand slug already exists.");

        entity.Name = dto.Name.Trim();
        entity.Slug = slug;
        entity.Description = dto.Description;
        entity.LogoUrl = dto.LogoUrl;
        entity.BannerUrl = dto.BannerUrl;
        entity.WebsiteUrl = dto.WebsiteUrl;
        entity.IsFeatured = dto.IsFeatured;
        entity.IsActive = dto.IsActive;
        entity.DisplayOrder = dto.DisplayOrder;
        entity.UpdatedAt = DateTime.UtcNow;

        _brands.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<BrandDto>.Ok(ProductMapper.ToBrandDto(entity), "Brand updated.");
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _brands.GetByIdAsync(id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result.Failure("Brand not found.");

        if (await _products.ExistsAsync(p => p.BrandId == id && !p.IsDeleted, cancellationToken))
            return Result.Failure("Cannot delete brand that has products.");

        entity.IsDeleted = true;
        entity.IsActive = false;
        entity.UpdatedAt = DateTime.UtcNow;
        _brands.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok("Brand deleted.");
    }
}

public class CollectionService : ICollectionService
{
    private readonly IRepository<Collection> _collections;
    private readonly IRepository<Product> _products;
    private readonly IUnitOfWork _unitOfWork;

    public CollectionService(
        IRepository<Collection> collections,
        IRepository<Product> products,
        IUnitOfWork unitOfWork)
    {
        _collections = collections;
        _products = products;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<IReadOnlyList<CollectionDto>>> GetAllAsync(bool activeOnly = true, CancellationToken cancellationToken = default)
    {
        var items = (await _collections.FindAsync(c =>
                !c.IsDeleted && (!activeOnly || c.IsActive), cancellationToken))
            .OrderByDescending(c => c.IsFeatured)
            .ThenBy(c => c.Name)
            .Select(ProductMapper.ToCollectionDto)
            .ToList();
        return Result<IReadOnlyList<CollectionDto>>.Ok(items);
    }

    public async Task<Result<IReadOnlyList<CollectionDto>>> GetFeaturedAsync(CancellationToken cancellationToken = default)
    {
        var items = (await _collections.FindAsync(c => !c.IsDeleted && c.IsActive && c.IsFeatured, cancellationToken))
            .OrderBy(c => c.Name)
            .Select(ProductMapper.ToCollectionDto)
            .ToList();
        return Result<IReadOnlyList<CollectionDto>>.Ok(items);
    }

    public async Task<Result<CollectionDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _collections.GetByIdAsync(id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result<CollectionDto>.Failure("Collection not found.");
        return Result<CollectionDto>.Ok(ProductMapper.ToCollectionDto(entity));
    }

    public async Task<Result<CollectionDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        var entity = (await _collections.FindAsync(c => c.Slug == normalized && !c.IsDeleted, cancellationToken)).FirstOrDefault();
        if (entity is null)
            return Result<CollectionDto>.Failure("Collection not found.");
        return Result<CollectionDto>.Ok(ProductMapper.ToCollectionDto(entity));
    }

    public async Task<Result<CollectionDto>> CreateAsync(CollectionDto dto, CancellationToken cancellationToken = default)
    {
        var slug = string.IsNullOrWhiteSpace(dto.Slug) ? ProductMapper.ToSlug(dto.Name) : dto.Slug.Trim().ToLowerInvariant();
        if (await _collections.ExistsAsync(c => c.Slug == slug && !c.IsDeleted, cancellationToken))
            return Result<CollectionDto>.Failure("Collection slug already exists.");

        var entity = new Collection
        {
            Name = dto.Name.Trim(),
            Slug = slug,
            Description = dto.Description,
            ImageUrl = dto.ImageUrl,
            BannerUrl = dto.BannerUrl,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            IsActive = dto.IsActive,
            IsFeatured = dto.IsFeatured
        };

        await _collections.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<CollectionDto>.Ok(ProductMapper.ToCollectionDto(entity), "Collection created.");
    }

    public async Task<Result<CollectionDto>> UpdateAsync(CollectionDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _collections.GetByIdAsync(dto.Id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result<CollectionDto>.Failure("Collection not found.");

        var slug = string.IsNullOrWhiteSpace(dto.Slug) ? ProductMapper.ToSlug(dto.Name) : dto.Slug.Trim().ToLowerInvariant();
        if (await _collections.ExistsAsync(c => c.Slug == slug && c.Id != dto.Id && !c.IsDeleted, cancellationToken))
            return Result<CollectionDto>.Failure("Collection slug already exists.");

        entity.Name = dto.Name.Trim();
        entity.Slug = slug;
        entity.Description = dto.Description;
        entity.ImageUrl = dto.ImageUrl;
        entity.BannerUrl = dto.BannerUrl;
        entity.StartDate = dto.StartDate;
        entity.EndDate = dto.EndDate;
        entity.IsActive = dto.IsActive;
        entity.IsFeatured = dto.IsFeatured;
        entity.UpdatedAt = DateTime.UtcNow;

        _collections.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<CollectionDto>.Ok(ProductMapper.ToCollectionDto(entity), "Collection updated.");
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _collections.GetByIdAsync(id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result.Failure("Collection not found.");

        if (await _products.ExistsAsync(p => p.CollectionId == id && !p.IsDeleted, cancellationToken))
            return Result.Failure("Cannot delete a collection that still has products. Reassign products first.");

        entity.IsDeleted = true;
        entity.IsActive = false;
        entity.UpdatedAt = DateTime.UtcNow;
        _collections.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok("Collection deleted.");
    }
}
