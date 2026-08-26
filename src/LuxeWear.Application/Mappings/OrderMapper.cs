using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Orders;
using LuxeWear.Application.DTOs.Shopping;
using LuxeWear.Domain.Entities.Orders;
using LuxeWear.Domain.Entities.Shopping;

namespace LuxeWear.Application.Mappings;

public static class OrderMapper
{
    public static OrderDto ToDto(Order order) =>
        new()
        {
            Id = order.Id,
            OrderNumber = order.OrderNumber,
            UserId = order.UserId,
            Status = order.Status,
            SubTotal = order.SubTotal,
            DiscountAmount = order.DiscountAmount,
            TaxAmount = order.TaxAmount,
            ShippingAmount = order.ShippingAmount,
            GiftWrapAmount = order.GiftWrapAmount,
            TotalAmount = order.TotalAmount,
            CouponCode = order.CouponCode,
            PaymentMethod = order.PaymentMethod,
            PaymentStatus = order.PaymentStatus,
            CreatedAt = order.CreatedAt,
            ItemCount = order.Items?.Sum(i => i.Quantity) ?? 0
        };

    public static OrderItemDto ToItemDto(OrderItem item) =>
        new()
        {
            Id = item.Id,
            ProductId = item.ProductId,
            ProductVariantId = item.ProductVariantId,
            ProductName = item.ProductName,
            Sku = item.Sku,
            Size = item.Size,
            Color = item.Color,
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice,
            DiscountAmount = item.DiscountAmount,
            TaxAmount = item.TaxAmount,
            TotalPrice = item.TotalPrice,
            ImageUrl = item.ImageUrl
        };

    public static OrderTimelineDto ToTimelineDto(OrderStatusHistory h) =>
        new()
        {
            Status = h.Status,
            Notes = h.Notes,
            ChangedBy = h.ChangedBy,
            ChangedAt = h.ChangedAt
        };

    public static OrderDetailDto ToDetailDto(Order order) =>
        new()
        {
            Id = order.Id,
            OrderNumber = order.OrderNumber,
            UserId = order.UserId,
            Status = order.Status,
            SubTotal = order.SubTotal,
            DiscountAmount = order.DiscountAmount,
            TaxAmount = order.TaxAmount,
            ShippingAmount = order.ShippingAmount,
            GiftWrapAmount = order.GiftWrapAmount,
            TotalAmount = order.TotalAmount,
            CouponCode = order.CouponCode,
            PaymentMethod = order.PaymentMethod,
            PaymentStatus = order.PaymentStatus,
            CreatedAt = order.CreatedAt,
            ItemCount = order.Items?.Sum(i => i.Quantity) ?? 0,
            BillingAddressJson = order.BillingAddressJson,
            ShippingAddressJson = order.ShippingAddressJson,
            CustomerNotes = order.CustomerNotes,
            InternalNotes = order.InternalNotes,
            EstimatedDeliveryDate = order.EstimatedDeliveryDate,
            CancelledAt = order.CancelledAt,
            CancelReason = order.CancelReason,
            Items = order.Items?.Select(ToItemDto).ToList() ?? new(),
            Timeline = order.StatusHistory?.OrderBy(h => h.ChangedAt).Select(ToTimelineDto).ToList() ?? new(),
            Invoice = order.Invoice is null ? null : ToInvoiceDto(order.Invoice, order),
            Shipments = order.Shipments?.Select(ToShipmentDto).ToList() ?? new()
        };

    public static InvoiceDto ToInvoiceDto(Invoice invoice, Order? order = null) =>
        new()
        {
            Id = invoice.Id,
            OrderId = invoice.OrderId,
            InvoiceNumber = invoice.InvoiceNumber,
            InvoiceDate = invoice.InvoiceDate,
            QrCodeData = invoice.QrCodeData,
            PdfPath = invoice.PdfPath,
            SubTotal = invoice.SubTotal,
            TaxTotal = invoice.TaxTotal,
            ShippingTotal = invoice.ShippingTotal,
            DiscountTotal = invoice.DiscountTotal,
            GrandTotal = invoice.GrandTotal,
            IsEmailed = invoice.IsEmailed,
            OrderNumber = order?.OrderNumber ?? invoice.Order?.OrderNumber,
            Items = (order?.Items ?? invoice.Order?.Items)?.Select(ToItemDto).ToList() ?? new()
        };

    public static ShipmentDto ToShipmentDto(Shipment s) =>
        new()
        {
            Id = s.Id,
            OrderId = s.OrderId,
            TrackingNumber = s.TrackingNumber,
            CourierName = s.CourierName,
            CourierService = s.CourierService,
            ShippingStatus = s.ShippingStatus,
            ShippedAt = s.ShippedAt,
            EstimatedDelivery = s.EstimatedDelivery,
            DeliveredAt = s.DeliveredAt,
            TrackingHistory = s.TrackingHistory?.OrderBy(t => t.Timestamp).Select(t => new TrackingDto
            {
                Id = t.Id,
                Status = t.Status,
                Location = t.Location,
                Description = t.Description,
                Timestamp = t.Timestamp
            }).ToList() ?? new()
        };

    public static ReturnRequestDto ToReturnDto(ReturnRequest r) =>
        new()
        {
            Id = r.Id,
            OrderId = r.OrderId,
            OrderItemId = r.OrderItemId,
            UserId = r.UserId,
            Reason = r.Reason,
            Description = r.Description,
            Status = r.Status,
            RequestType = r.RequestType,
            RefundAmount = r.RefundAmount,
            AdminNotes = r.AdminNotes,
            CreatedAt = r.CreatedAt
        };
}

public static class CartMapper
{
    public static CartItemDto ToItemDto(CartItem item, Domain.Entities.Catalog.Product? product = null, Domain.Entities.Catalog.ProductVariant? variant = null)
    {
        product ??= item.Product;
        variant ??= item.ProductVariant;

        return new CartItemDto
        {
            Id = item.Id,
            ProductId = item.ProductId,
            ProductVariantId = item.ProductVariantId,
            ProductName = product?.Name ?? "Product",
            Sku = variant?.Sku ?? product?.Sku ?? string.Empty,
            Size = variant?.Size,
            Color = variant?.Color,
            ImageUrl = variant?.ImageUrl
                       ?? product?.Images?.FirstOrDefault(i => i.IsPrimary)?.ImageUrl
                       ?? product?.Images?.OrderBy(i => i.DisplayOrder).FirstOrDefault()?.ImageUrl,
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice,
            IsSavedForLater = item.IsSavedForLater,
            GiftWrap = item.GiftWrap,
            AvailableStock = variant?.StockQuantity ?? product?.StockQuantity ?? 0
        };
    }

    public static CartDto ToDto(ShoppingCart cart, CartTotals totals, IEnumerable<CartItemDto> activeItems, IEnumerable<CartItemDto> savedItems) =>
        new()
        {
            Id = cart.Id,
            UserId = cart.UserId,
            SessionId = cart.SessionId,
            CouponCode = cart.CouponCode,
            Items = activeItems.ToList(),
            SavedForLater = savedItems.ToList(),
            SubTotal = totals.SubTotal,
            Discount = totals.Discount,
            Tax = totals.Tax,
            Shipping = totals.Shipping,
            GiftWrap = totals.GiftWrap,
            Total = totals.Total,
            ItemCount = activeItems.Sum(i => i.Quantity)
        };
}
