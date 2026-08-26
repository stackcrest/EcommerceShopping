using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Logging;

public class ActivityLog : BaseEntity
{
    public string? UserId { get; set; }
    public string ActivityType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public string? Metadata { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
