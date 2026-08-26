using LuxeWear.Domain.Enums;

namespace LuxeWear.Application.DTOs.Marketing;

public class CouponDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public CouponType Type { get; set; }
    public decimal Value { get; set; }
    public decimal MinimumOrderAmount { get; set; }
    public decimal? MaximumDiscount { get; set; }
    public int? UsageLimit { get; set; }
    public int UsageCount { get; set; }
    public int PerUserLimit { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsActive { get; set; }
}

public class PromotionDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public string Type { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsActive { get; set; }
    public int DisplayOrder { get; set; }
    public decimal? DiscountPercentage { get; set; }
}

public class ApplyCouponDto
{
    public string Code { get; set; } = string.Empty;
    public Guid? CartId { get; set; }
    public string? SessionId { get; set; }
    public decimal? OrderSubTotal { get; set; }
}

public class CouponApplicationResultDto
{
    public bool IsValid { get; set; }
    public string Code { get; set; } = string.Empty;
    public decimal DiscountAmount { get; set; }
    public string? Message { get; set; }
    public CouponType? Type { get; set; }
}
