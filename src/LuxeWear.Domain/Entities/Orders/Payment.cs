using LuxeWear.Domain.Common;
using LuxeWear.Domain.Enums;

namespace LuxeWear.Domain.Entities.Orders;

public class Payment : BaseEntity
{
    public Guid OrderId { get; set; }
    public string? TransactionId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public string? GatewayResponse { get; set; }
    public DateTime? PaidAt { get; set; }

    public Order? Order { get; set; }
}
