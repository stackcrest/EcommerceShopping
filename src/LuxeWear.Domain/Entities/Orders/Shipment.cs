using LuxeWear.Domain.Common;
using LuxeWear.Domain.Enums;

namespace LuxeWear.Domain.Entities.Orders;

public class Shipment : BaseEntity
{
    public Guid OrderId { get; set; }
    public string? TrackingNumber { get; set; }
    public string? CourierName { get; set; }
    public string? CourierService { get; set; }
    public ShippingStatus ShippingStatus { get; set; } = ShippingStatus.Pending;
    public DateTime? ShippedAt { get; set; }
    public DateTime? EstimatedDelivery { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public string? LabelUrl { get; set; }

    public Order? Order { get; set; }
    public ICollection<TrackingHistory> TrackingHistory { get; set; } = new List<TrackingHistory>();
}
