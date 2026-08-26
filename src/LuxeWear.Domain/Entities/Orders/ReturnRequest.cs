using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Orders;

public class ReturnRequest : BaseEntity
{
    public Guid OrderId { get; set; }
    public Guid OrderItemId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = "Pending";
    public string RequestType { get; set; } = "Return";
    public decimal? RefundAmount { get; set; }
    public string? AdminNotes { get; set; }
    public DateTime? ProcessedAt { get; set; }

    public Order? Order { get; set; }
    public OrderItem? OrderItem { get; set; }
    public ICollection<Refund> Refunds { get; set; } = new List<Refund>();
}
