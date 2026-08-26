using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Cms;

public class Announcement : BaseEntity
{
    public string Message { get; set; } = string.Empty;
    public string? LinkUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? BackgroundColor { get; set; }
    public string? TextColor { get; set; }
}
