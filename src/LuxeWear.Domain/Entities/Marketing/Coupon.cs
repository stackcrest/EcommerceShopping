using LuxeWear.Domain.Common;
using LuxeWear.Domain.Enums;

namespace LuxeWear.Domain.Entities.Marketing;

public class Coupon : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public CouponType Type { get; set; }
    public decimal Value { get; set; }
    public decimal MinimumOrderAmount { get; set; }
    public decimal? MaximumDiscount { get; set; }
    public int? UsageLimit { get; set; }
    public int UsageCount { get; set; }
    public int PerUserLimit { get; set; } = 1;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsActive { get; set; } = true;
    public string? ApplicableCategoryIds { get; set; }
    public string? ApplicableBrandIds { get; set; }
    public string? ApplicableProductIds { get; set; }

    public ICollection<CouponUsage> Usages { get; set; } = new List<CouponUsage>();
}
