using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Cms;

public class Slider : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<SliderItem> Items { get; set; } = new List<SliderItem>();
}
