using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Catalog;

public class ProductReview : BaseEntity
{
    public Guid ProductId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Title { get; set; }
    public string? Comment { get; set; }
    public string? ImageUrls { get; set; }
    public bool IsApproved { get; set; }
    public bool IsRecommended { get; set; }
    public string? AdminReply { get; set; }
    public DateTime? RepliedAt { get; set; }

    public Product? Product { get; set; }
}
