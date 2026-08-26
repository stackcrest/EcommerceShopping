using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Catalog;

namespace LuxeWear.Application.Interfaces;

public interface IProductService
{
    Task<Result<PagedResult<ProductListDto>>> GetFilteredAsync(ProductFilterDto filter, CancellationToken cancellationToken = default);
    Task<Result<ProductDetailDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<ProductDetailDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<Result<ProductDto>> CreateAsync(ProductCreateDto dto, CancellationToken cancellationToken = default);
    Task<Result<ProductDto>> UpdateAsync(ProductUpdateDto dto, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<ProductListDto>>> GetRelatedAsync(Guid productId, int take = 8, CancellationToken cancellationToken = default);
    Task<Result<bool>> CheckStockAsync(Guid productId, Guid? variantId, int quantity, CancellationToken cancellationToken = default);
}
