using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Cms;

public class WebsiteSetting : BaseEntity
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Group { get; set; }
    public string? Description { get; set; }
}
