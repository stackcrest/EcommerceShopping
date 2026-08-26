namespace LuxeWear.Domain.Enums;

public enum OrderStatus
{
    Placed = 1,
    PaymentReceived,
    Processing,
    Packed,
    Shipped,
    OutForDelivery,
    Delivered,
    Cancelled,
    Returned,
    Refunded
}
