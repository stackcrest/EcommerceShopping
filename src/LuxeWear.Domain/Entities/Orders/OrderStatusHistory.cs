using LuxeWear.Domain.Common;
using LuxeWear.Domain.Enums;

namespace LuxeWear.Domain.Entities.Orders;

public class OrderStatusHistory : BaseEntity
{
    public Guid OrderId { get; set; }
    public OrderStatus Status { get; set; }
    public string? Notes { get; set; }
    public string? ChangedBy { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    public Order? Order { get; set; }
}
