using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Catalog;

namespace LuxeWear.Application.Interfaces;

public interface ICategoryService
{
    Task<Result<IReadOnlyList<CategoryDto>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<CategoryTreeDto>>> GetTreeAsync(CancellationToken cancellationToken = default);
    Task<Result<CategoryDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<CategoryDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<Result<CategoryDto>> CreateAsync(CategoryDto dto, CancellationToken cancellationToken = default);
    Task<Result<CategoryDto>> UpdateAsync(CategoryDto dto, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IBrandService
{
    Task<Result<IReadOnlyList<BrandDto>>> GetAllAsync(bool activeOnly = true, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<BrandDto>>> GetFeaturedAsync(CancellationToken cancellationToken = default);
    Task<Result<BrandDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<BrandDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<Result<BrandDto>> CreateAsync(BrandDto dto, CancellationToken cancellationToken = default);
    Task<Result<BrandDto>> UpdateAsync(BrandDto dto, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ICollectionService
{
    Task<Result<IReadOnlyList<CollectionDto>>> GetAllAsync(bool activeOnly = true, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<CollectionDto>>> GetFeaturedAsync(CancellationToken cancellationToken = default);
    Task<Result<CollectionDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<CollectionDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<Result<CollectionDto>> CreateAsync(CollectionDto dto, CancellationToken cancellationToken = default);
    Task<Result<CollectionDto>> UpdateAsync(CollectionDto dto, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
