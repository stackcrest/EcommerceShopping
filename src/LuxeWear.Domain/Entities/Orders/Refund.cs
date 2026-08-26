using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Orders;

public class Refund : BaseEntity
{
    public Guid OrderId { get; set; }
    public Guid? ReturnRequestId { get; set; }
    public decimal Amount { get; set; }
    public string? Reason { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime? ProcessedAt { get; set; }
    public string? TransactionId { get; set; }

    public Order? Order { get; set; }
    public ReturnRequest? ReturnRequest { get; set; }
}
