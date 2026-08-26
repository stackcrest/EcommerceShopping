using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Shopping;

public class Wishlist : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public string? ShareToken { get; set; }
    public string Name { get; set; } = "My Wishlist";

    public ICollection<WishlistItem> Items { get; set; } = new List<WishlistItem>();
}
