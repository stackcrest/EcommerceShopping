using LuxeWear.Domain.Common;
using LuxeWear.Domain.Entities.Catalog;

namespace LuxeWear.Domain.Entities.Shopping;

public class CompareItem : BaseEntity
{
    public string? UserId { get; set; }
    public string? SessionId { get; set; }
    public Guid ProductId { get; set; }

    public Product? Product { get; set; }
}
