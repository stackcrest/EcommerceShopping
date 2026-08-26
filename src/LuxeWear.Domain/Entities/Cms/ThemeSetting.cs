using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Cms;

public class ThemeSetting : BaseEntity
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Group { get; set; } = "Colors";
}
