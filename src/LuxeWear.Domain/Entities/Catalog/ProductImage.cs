using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Catalog;

public class ProductImage : BaseEntity
{
    public Guid ProductId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? AltText { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsPrimary { get; set; }
    public string? ColorVariant { get; set; }

    public Product? Product { get; set; }
}
