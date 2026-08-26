using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Marketing;

public class Promotion : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public string Type { get; set; } = "Featured";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }
    public decimal? DiscountPercentage { get; set; }

    public ICollection<PromotionProduct> Products { get; set; } = new List<PromotionProduct>();
}
