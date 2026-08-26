using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Cms;

public class Testimonial : BaseEntity
{
    public string CustomerName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string Content { get; set; } = string.Empty;
    public int Rating { get; set; }
    public bool IsApproved { get; set; }
    public int DisplayOrder { get; set; }
}
