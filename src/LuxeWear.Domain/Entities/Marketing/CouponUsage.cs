using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Marketing;

public class CouponUsage : BaseEntity
{
    public Guid CouponId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public Guid OrderId { get; set; }
    public DateTime UsedAt { get; set; } = DateTime.UtcNow;
    public decimal DiscountApplied { get; set; }

    public Coupon? Coupon { get; set; }
}
