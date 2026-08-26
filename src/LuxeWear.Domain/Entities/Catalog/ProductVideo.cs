using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Catalog;

public class ProductVideo : BaseEntity
{
    public Guid ProductId { get; set; }
    public string VideoUrl { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public string? Title { get; set; }
    public int DisplayOrder { get; set; }

    public Product? Product { get; set; }
}
