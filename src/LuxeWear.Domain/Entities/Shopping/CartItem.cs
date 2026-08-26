using LuxeWear.Domain.Common;
using LuxeWear.Domain.Entities.Catalog;

namespace LuxeWear.Domain.Entities.Shopping;

public class CartItem : BaseEntity
{
    public Guid ShoppingCartId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public int Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public bool IsSavedForLater { get; set; }
    public bool GiftWrap { get; set; }

    public ShoppingCart? ShoppingCart { get; set; }
    public Product? Product { get; set; }
    public ProductVariant? ProductVariant { get; set; }
}
