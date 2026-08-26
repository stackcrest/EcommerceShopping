using LuxeWear.Domain.Enums;

namespace LuxeWear.Application.Common;

public static class OrderStatusTransitions
{
    private static readonly Dictionary<OrderStatus, HashSet<OrderStatus>> Allowed = new()
    {
        [OrderStatus.Placed] = new() { OrderStatus.PaymentReceived, OrderStatus.Processing, OrderStatus.Cancelled },
        [OrderStatus.PaymentReceived] = new() { OrderStatus.Processing, OrderStatus.Cancelled },
        [OrderStatus.Processing] = new() { OrderStatus.Packed, OrderStatus.Cancelled },
        [OrderStatus.Packed] = new() { OrderStatus.Shipped, OrderStatus.Cancelled },
        [OrderStatus.Shipped] = new() { OrderStatus.OutForDelivery, OrderStatus.Delivered },
        [OrderStatus.OutForDelivery] = new() { OrderStatus.Delivered, OrderStatus.Returned },
        [OrderStatus.Delivered] = new() { OrderStatus.Returned, OrderStatus.Refunded },
        [OrderStatus.Cancelled] = new() { OrderStatus.Refunded },
        [OrderStatus.Returned] = new() { OrderStatus.Refunded },
        [OrderStatus.Refunded] = new()
    };

    public static bool CanTransition(OrderStatus from, OrderStatus to, bool adminOverride = false)
    {
        if (from == to)
            return true;

        if (adminOverride)
            return true;

        return Allowed.TryGetValue(from, out var next) && next.Contains(to);
    }

    public static IReadOnlyCollection<OrderStatus> GetAllowedNext(OrderStatus from) =>
        Allowed.TryGetValue(from, out var next) ? next.ToList() : Array.Empty<OrderStatus>();
}
