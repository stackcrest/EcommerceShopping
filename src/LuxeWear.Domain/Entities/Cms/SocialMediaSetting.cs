using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Cms;

public class SocialMediaSetting : BaseEntity
{
    public string Platform { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string? IconClass { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }
}
