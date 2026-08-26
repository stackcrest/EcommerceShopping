using LuxeWear.Domain.Enums;

namespace LuxeWear.Application.DTOs.Shopping;

public class CartDto
{
    public Guid Id { get; set; }
    public string? UserId { get; set; }
    public string? SessionId { get; set; }
    public string? CouponCode { get; set; }
    public List<CartItemDto> Items { get; set; } = new();
    public List<CartItemDto> SavedForLater { get; set; } = new();
    public decimal SubTotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Tax { get; set; }
    public decimal Shipping { get; set; }
    public decimal GiftWrap { get; set; }
    public decimal Total { get; set; }
    public int ItemCount { get; set; }
}

public class CartItemDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string? Size { get; set; }
    public string? Color { get; set; }
    public string? ImageUrl { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal => UnitPrice * Quantity;
    public bool IsSavedForLater { get; set; }
    public bool GiftWrap { get; set; }
    public int AvailableStock { get; set; }
}

public class AddToCartDto
{
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public int Quantity { get; set; } = 1;
    public bool GiftWrap { get; set; }
    public string? SessionId { get; set; }
}

public class UpdateCartItemDto
{
    public Guid CartItemId { get; set; }
    public int Quantity { get; set; }
    public bool? GiftWrap { get; set; }
}

public class WishlistDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? ShareToken { get; set; }
    public string? ShareUrl { get; set; }
    public List<WishlistItemDto> Items { get; set; } = new();
}

public class WishlistItemDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public decimal BasePrice { get; set; }
    public decimal? SalePrice { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime AddedAt { get; set; }
}

public class CheckoutAddressDto
{
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}

public class CheckoutDto
{
    public Guid CartId { get; set; }
    public CheckoutAddressDto ShippingAddress { get; set; } = new();
    public CheckoutAddressDto? BillingAddress { get; set; }
    public bool BillingSameAsShipping { get; set; } = true;
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;
    public string? CouponCode { get; set; }
    public string? CustomerNotes { get; set; }
    public string DeliveryOption { get; set; } = "Standard";
    public decimal SubTotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Tax { get; set; }
    public decimal Shipping { get; set; }
    public decimal GiftWrap { get; set; }
    public decimal Total { get; set; }
}

public class PlaceOrderDto
{
    public Guid? CartId { get; set; }
    public string? SessionId { get; set; }
    public CheckoutAddressDto ShippingAddress { get; set; } = new();
    public CheckoutAddressDto? BillingAddress { get; set; }
    public bool BillingSameAsShipping { get; set; } = true;
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;
    public string? CouponCode { get; set; }
    public string? CustomerNotes { get; set; }
}
