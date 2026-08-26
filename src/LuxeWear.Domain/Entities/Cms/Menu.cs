using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Cms;

public class Menu : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = "Header";
    public bool IsActive { get; set; } = true;

    public ICollection<MenuItem> Items { get; set; } = new List<MenuItem>();
}
