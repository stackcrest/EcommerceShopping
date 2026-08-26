using LuxeWear.Domain.Common;
using LuxeWear.Domain.Entities.Catalog;

namespace LuxeWear.Domain.Entities.Cms;

public class LookbookItem : BaseEntity
{
    public Guid LookbookId { get; set; }
    public Guid? ProductId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }

    public Lookbook? Lookbook { get; set; }
    public Product? Product { get; set; }
}
