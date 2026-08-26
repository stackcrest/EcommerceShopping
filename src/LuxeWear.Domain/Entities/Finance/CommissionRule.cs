using LuxeWear.Domain.Common;
using LuxeWear.Domain.Entities.Catalog;
using LuxeWear.Domain.Enums;

namespace LuxeWear.Domain.Entities.Finance;

public class CommissionRule : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public CommissionType Type { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? BrandId { get; set; }
    public string? SellerId { get; set; }
    public decimal Percentage { get; set; }
    public decimal? FixedAmount { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; } = true;
    public int Priority { get; set; }

    public Product? Product { get; set; }
    public Category? Category { get; set; }
    public Brand? Brand { get; set; }
}
