using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Blog;

public class BlogPost : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Excerpt { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? FeaturedImageUrl { get; set; }
    public string? AuthorId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public Guid? CategoryId { get; set; }
    public bool IsPublished { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public int ViewCount { get; set; }
    public string? MetaTitle { get; set; }
    public string? MetaDescription { get; set; }
    public bool AllowComments { get; set; } = true;

    public BlogCategory? Category { get; set; }
    public ICollection<BlogPostTag> PostTags { get; set; } = new List<BlogPostTag>();
    public ICollection<BlogComment> Comments { get; set; } = new List<BlogComment>();
}
