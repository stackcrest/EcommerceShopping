using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Shopping;

public class ShoppingCart : BaseEntity
{
    public string? UserId { get; set; }
    public string? SessionId { get; set; }
    public string? CouponCode { get; set; }

    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}
