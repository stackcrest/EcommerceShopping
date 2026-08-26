namespace LuxeWear.Domain.Enums;

public enum ShippingStatus
{
    Pending = 1,
    LabelCreated,
    PickedUp,
    InTransit,
    OutForDelivery,
    Delivered,
    Failed,
    Returned
}
