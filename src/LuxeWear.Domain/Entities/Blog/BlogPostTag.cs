using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Blog;

public class BlogPostTag : BaseEntity
{
    public Guid BlogPostId { get; set; }
    public Guid BlogTagId { get; set; }

    public BlogPost? BlogPost { get; set; }
    public BlogTag? BlogTag { get; set; }
}
