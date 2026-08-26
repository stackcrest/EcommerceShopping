using FluentAssertions;
using LuxeWear.Application.Mappings;
using LuxeWear.Domain.Entities.Catalog;
using LuxeWear.Domain.Entities.Orders;
using LuxeWear.Domain.Enums;

namespace LuxeWear.Tests.Unit;

public class ProductMapperTests
{
    [Theory]
    [InlineData("Silk Blazer", "silk-blazer")]
    [InlineData("  Luxe Coat!  ", "luxe-coat")]
    [InlineData("Men's Overshirt", "mens-overshirt")]
    public void ToSlug_normalizes_names(string name, string expected)
    {
        ProductMapper.ToSlug(name).Should().Be(expected);
    }

    [Fact]
    public void GetEffectivePrice_prefers_sale_when_lower()
    {
        var product = new Product { BasePrice = 2000m, SalePrice = 1499m };
        ProductMapper.GetEffectivePrice(product).Should().Be(1499m);
    }

    [Fact]
    public void GetEffectivePrice_uses_base_when_sale_invalid()
    {
        var product = new Product { BasePrice = 2000m, SalePrice = 2500m };
        ProductMapper.GetEffectivePrice(product).Should().Be(2000m);
    }

    [Fact]
    public void ToListDto_maps_core_fields_and_on_sale_flag()
    {
        var product = new Product
        {
            Name = "Cashmere Scarf",
            Slug = "cashmere-scarf",
            Sku = "SCF-01",
            BasePrice = 3500m,
            SalePrice = 2999m,
            StockQuantity = 12,
            IsFeatured = true
        };

        var dto = ProductMapper.ToListDto(product, "Maison", "Accessories");

        dto.Name.Should().Be("Cashmere Scarf");
        dto.BrandName.Should().Be("Maison");
        dto.CategoryName.Should().Be("Accessories");
        dto.EffectivePrice.Should().Be(2999m);
        dto.IsOnSale.Should().BeTrue();
        dto.IsFeatured.Should().BeTrue();
    }
}

public class OrderMapperTests
{
    [Fact]
    public void ToDto_maps_totals_and_item_count()
    {
        var order = new Order
        {
            OrderNumber = "LW-1001",
            UserId = "user-1",
            Status = OrderStatus.Processing,
            SubTotal = 1000m,
            DiscountAmount = 50m,
            TaxAmount = 171m,
            ShippingAmount = 0m,
            GiftWrapAmount = 49m,
            TotalAmount = 1170m,
            CouponCode = "SAVE50",
            PaymentMethod = PaymentMethod.CreditCard,
            PaymentStatus = PaymentStatus.Captured,
            Items =
            {
                new OrderItem { Quantity = 2, TotalPrice = 500m },
                new OrderItem { Quantity = 1, TotalPrice = 500m }
            }
        };

        var dto = OrderMapper.ToDto(order);

        dto.OrderNumber.Should().Be("LW-1001");
        dto.Status.Should().Be(OrderStatus.Processing);
        dto.ItemCount.Should().Be(3);
        dto.TotalAmount.Should().Be(1170m);
        dto.CouponCode.Should().Be("SAVE50");
    }

    [Fact]
    public void ToDetailDto_includes_timeline_and_items()
    {
        var order = new Order
        {
            OrderNumber = "LW-1002",
            Status = OrderStatus.Shipped,
            Items = { new OrderItem { ProductName = "Coat", Quantity = 1, UnitPrice = 5000m, TotalPrice = 5000m } },
            StatusHistory =
            {
                new OrderStatusHistory { Status = OrderStatus.Placed, ChangedAt = DateTime.UtcNow.AddHours(-2), ChangedBy = "system" },
                new OrderStatusHistory { Status = OrderStatus.Shipped, ChangedAt = DateTime.UtcNow, ChangedBy = "admin" }
            }
        };

        var dto = OrderMapper.ToDetailDto(order);

        dto.Items.Should().HaveCount(1);
        dto.Timeline.Should().HaveCount(2);
        dto.Timeline.Select(t => t.Status).Should().ContainInOrder(OrderStatus.Placed, OrderStatus.Shipped);
    }
}
