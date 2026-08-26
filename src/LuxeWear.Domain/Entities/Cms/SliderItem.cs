using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Cms;

public class SliderItem : BaseEntity
{
    public Guid SliderId { get; set; }
    public string? Title { get; set; }
    public string? Subtitle { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? LinkUrl { get; set; }
    public int DisplayOrder { get; set; }

    public Slider? Slider { get; set; }
}
