using LuxeWear.Domain.Common;
using LuxeWear.Domain.Entities.Catalog;

namespace LuxeWear.Domain.Entities.Shopping;

public class WishlistItem : BaseEntity
{
    public Guid WishlistId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;

    public Wishlist? Wishlist { get; set; }
    public Product? Product { get; set; }
    public ProductVariant? ProductVariant { get; set; }
}
