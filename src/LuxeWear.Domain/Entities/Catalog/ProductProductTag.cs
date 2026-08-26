using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Catalog;

public class ProductProductTag : BaseEntity
{
    public Guid ProductId { get; set; }
    public Guid ProductTagId { get; set; }

    public Product? Product { get; set; }
    public ProductTag? ProductTag { get; set; }
}
