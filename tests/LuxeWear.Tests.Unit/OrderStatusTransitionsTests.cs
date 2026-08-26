using FluentAssertions;
using LuxeWear.Application.Common;
using LuxeWear.Domain.Enums;

namespace LuxeWear.Tests.Unit;

public class OrderStatusTransitionsTests
{
    [Theory]
    [InlineData(OrderStatus.Placed, OrderStatus.PaymentReceived)]
    [InlineData(OrderStatus.Placed, OrderStatus.Processing)]
    [InlineData(OrderStatus.Placed, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.PaymentReceived, OrderStatus.Processing)]
    [InlineData(OrderStatus.Processing, OrderStatus.Packed)]
    [InlineData(OrderStatus.Packed, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Shipped, OrderStatus.OutForDelivery)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Delivered)]
    [InlineData(OrderStatus.OutForDelivery, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Returned)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Refunded)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Refunded)]
    [InlineData(OrderStatus.Returned, OrderStatus.Refunded)]
    public void CanTransition_allows_valid_paths(OrderStatus from, OrderStatus to)
    {
        OrderStatusTransitions.CanTransition(from, to).Should().BeTrue();
    }

    [Theory]
    [InlineData(OrderStatus.Placed, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Placed, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Processing, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Refunded, OrderStatus.Placed)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Processing)]
    public void CanTransition_rejects_invalid_paths(OrderStatus from, OrderStatus to)
    {
        OrderStatusTransitions.CanTransition(from, to).Should().BeFalse();
    }

    [Fact]
    public void CanTransition_same_status_is_allowed()
    {
        OrderStatusTransitions.CanTransition(OrderStatus.Packed, OrderStatus.Packed).Should().BeTrue();
    }

    [Fact]
    public void CanTransition_admin_override_allows_any_change()
    {
        OrderStatusTransitions.CanTransition(OrderStatus.Placed, OrderStatus.Delivered, adminOverride: true)
            .Should().BeTrue();
    }

    [Fact]
    public void GetAllowedNext_returns_expected_for_placed()
    {
        var next = OrderStatusTransitions.GetAllowedNext(OrderStatus.Placed);
        next.Should().BeEquivalentTo(new[]
        {
            OrderStatus.PaymentReceived,
            OrderStatus.Processing,
            OrderStatus.Cancelled
        });
    }

    [Fact]
    public void GetAllowedNext_refunded_has_no_further_states()
    {
        OrderStatusTransitions.GetAllowedNext(OrderStatus.Refunded).Should().BeEmpty();
    }
}
