using LuxeWear.Domain.Common;
using LuxeWear.Domain.Entities.Catalog;

namespace LuxeWear.Domain.Entities.Finance;

public class CommissionTransaction : BaseEntity
{
    public Guid OrderId { get; set; }
    public Guid OrderItemId { get; set; }
    public Guid? CommissionRuleId { get; set; }
    public decimal Amount { get; set; }
    public decimal Percentage { get; set; }
    public Guid ProductId { get; set; }
    public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "Pending";
    public string? Notes { get; set; }

    public CommissionRule? CommissionRule { get; set; }
    public Product? Product { get; set; }
}
