using LuxeWear.Domain.Common;
using LuxeWear.Domain.Entities.Catalog;

namespace LuxeWear.Domain.Entities.Marketing;

public class PromotionProduct : BaseEntity
{
    public Guid PromotionId { get; set; }
    public Guid ProductId { get; set; }
    public decimal? SpecialPrice { get; set; }

    public Promotion? Promotion { get; set; }
    public Product? Product { get; set; }
}
