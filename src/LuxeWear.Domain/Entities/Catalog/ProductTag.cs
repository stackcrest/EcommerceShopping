using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Catalog;

public class ProductTag : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;

    public ICollection<ProductProductTag> ProductTags { get; set; } = new List<ProductProductTag>();
}
