using LuxeWear.Domain.Common;
using LuxeWear.Domain.Enums;

namespace LuxeWear.Domain.Entities.Cms;

public class Banner : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? MobileImageUrl { get; set; }
    /// <summary>Optional MP4/WebM used by the mobile cinema hero.</summary>
    public string? VideoUrl { get; set; }
    public string? LinkUrl { get; set; }
    public string? LinkText { get; set; }
    public BannerType Type { get; set; } = BannerType.Hero;
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? TargetPage { get; set; }
}
