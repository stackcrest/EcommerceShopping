namespace LuxeWear.Domain.Enums;

public enum PaymentStatus
{
    Pending = 1,
    Authorized,
    Captured,
    Failed,
    Refunded,
    PartiallyRefunded
}
