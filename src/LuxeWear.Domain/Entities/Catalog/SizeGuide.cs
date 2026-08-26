using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Catalog;

public class SizeGuide : BaseEntity
{
    public Guid? CategoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }

    public Category? Category { get; set; }
}
