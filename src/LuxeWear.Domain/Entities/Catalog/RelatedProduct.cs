using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Catalog;

public class RelatedProduct : BaseEntity
{
    public Guid ProductId { get; set; }
    public Guid RelatedProductId { get; set; }
    public string RelationType { get; set; } = "Related";

    public Product? Product { get; set; }
    public Product? Related { get; set; }
}
