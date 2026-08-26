using LuxeWear.Domain.Enums;

namespace LuxeWear.Application.DTOs.Orders;

public class OrderDto
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public OrderStatus Status { get; set; }
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal ShippingAmount { get; set; }
    public decimal GiftWrapAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string? CouponCode { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ItemCount { get; set; }
}

public class OrderDetailDto : OrderDto
{
    public string? BillingAddressJson { get; set; }
    public string? ShippingAddressJson { get; set; }
    public string? CustomerNotes { get; set; }
    public string? InternalNotes { get; set; }
    public DateTime? EstimatedDeliveryDate { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancelReason { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
    public List<OrderTimelineDto> Timeline { get; set; } = new();
    public InvoiceDto? Invoice { get; set; }
    public List<ShipmentDto> Shipments { get; set; } = new();
}

public class OrderItemDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string? Size { get; set; }
    public string? Color { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalPrice { get; set; }
    public string? ImageUrl { get; set; }
}

public class OrderStatusUpdateDto
{
    public Guid OrderId { get; set; }
    public OrderStatus Status { get; set; }
    public string? Notes { get; set; }
    public bool AdminOverride { get; set; }
}

public class OrderTimelineDto
{
    public OrderStatus Status { get; set; }
    public string? Notes { get; set; }
    public string? ChangedBy { get; set; }
    public DateTime ChangedAt { get; set; }
}

public class InvoiceDto
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public string? QrCodeData { get; set; }
    public string? PdfPath { get; set; }
    public decimal SubTotal { get; set; }
    public decimal TaxTotal { get; set; }
    public decimal ShippingTotal { get; set; }
    public decimal DiscountTotal { get; set; }
    public decimal GrandTotal { get; set; }
    public bool IsEmailed { get; set; }
    public string? OrderNumber { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
}

public class ShipmentDto
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public string? TrackingNumber { get; set; }
    public string? CourierName { get; set; }
    public string? CourierService { get; set; }
    public ShippingStatus ShippingStatus { get; set; }
    public DateTime? ShippedAt { get; set; }
    public DateTime? EstimatedDelivery { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public List<TrackingDto> TrackingHistory { get; set; } = new();
}

public class TrackingDto
{
    public Guid Id { get; set; }
    public ShippingStatus Status { get; set; }
    public string? Location { get; set; }
    public string? Description { get; set; }
    public DateTime Timestamp { get; set; }
}

public class ReturnRequestDto
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Guid OrderItemId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = "Pending";
    public string RequestType { get; set; } = "Return";
    public decimal? RefundAmount { get; set; }
    public string? AdminNotes { get; set; }
    public DateTime CreatedAt { get; set; }
}
