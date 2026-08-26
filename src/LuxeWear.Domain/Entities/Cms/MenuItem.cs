using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Cms;

public class MenuItem : BaseEntity
{
    public Guid MenuId { get; set; }
    public Guid? ParentMenuItemId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Url { get; set; }
    public int DisplayOrder { get; set; }
    public bool OpenInNewTab { get; set; }
    public string? CssClass { get; set; }
    public string? IconClass { get; set; }

    public Menu? Menu { get; set; }
    public MenuItem? ParentMenuItem { get; set; }
    public ICollection<MenuItem> Children { get; set; } = new List<MenuItem>();
}
