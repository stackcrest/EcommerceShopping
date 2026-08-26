using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Cms;

public class Lookbook : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? CoverImageUrl { get; set; }
    public bool IsPublished { get; set; }
    public DateTime? PublishedAt { get; set; }

    public ICollection<LookbookItem> Items { get; set; } = new List<LookbookItem>();
}
