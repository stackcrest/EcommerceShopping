using LuxeWear.Domain.Common;
using LuxeWear.Domain.Enums;

namespace LuxeWear.Domain.Entities.Orders;

public class TrackingHistory : BaseEntity
{
    public Guid ShipmentId { get; set; }
    public ShippingStatus Status { get; set; }
    public string? Location { get; set; }
    public string? Description { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public Shipment? Shipment { get; set; }
}
