using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Blog;

public class BlogComment : BaseEntity
{
    public Guid BlogPostId { get; set; }
    public string? UserId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string? AuthorEmail { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsApproved { get; set; }
    public Guid? ParentCommentId { get; set; }

    public BlogPost? BlogPost { get; set; }
    public BlogComment? ParentComment { get; set; }
    public ICollection<BlogComment> Replies { get; set; } = new List<BlogComment>();
}
