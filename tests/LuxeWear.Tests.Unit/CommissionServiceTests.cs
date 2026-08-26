using System.Linq.Expressions;
using FluentAssertions;
using LuxeWear.Application.Services;
using LuxeWear.Domain.Entities.Catalog;
using LuxeWear.Domain.Entities.Finance;
using LuxeWear.Domain.Entities.Orders;
using LuxeWear.Domain.Enums;
using LuxeWear.Domain.Interfaces;
using Moq;

namespace LuxeWear.Tests.Unit;

public class CommissionServiceTests
{
    private readonly Mock<IRepository<CommissionRule>> _rules = new();
    private readonly Mock<IRepository<CommissionTransaction>> _transactions = new();
    private readonly Mock<IRepository<Order>> _orders = new();
    private readonly Mock<IRepository<OrderItem>> _orderItems = new();
    private readonly Mock<IRepository<Product>> _products = new();
    private readonly Mock<IUnitOfWork> _uow = new();

    private CommissionService CreateSut() => new(
        _rules.Object,
        _transactions.Object,
        _orders.Object,
        _orderItems.Object,
        _products.Object,
        _uow.Object);

    [Fact]
    public async Task CalculateForOrderAsync_fails_when_order_missing()
    {
        _orders.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Order?)null);

        var result = await CreateSut().CalculateForOrderAsync(Guid.NewGuid());

        result.Success.Should().BeFalse();
        result.Message.Should().Contain("not found");
    }

    [Fact]
    public async Task CalculateForOrderAsync_uses_product_rule_percentage()
    {
        var orderId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var brandId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();

        var order = new Order { Id = orderId, OrderNumber = "LW-1" };
        var item = new OrderItem
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            ProductId = productId,
            TotalPrice = 1000m
        };
        var product = new Product
        {
            Id = productId,
            Name = "Blazer",
            BrandId = brandId,
            CategoryId = categoryId
        };
        var rule = new CommissionRule
        {
            Id = Guid.NewGuid(),
            Name = "Product 10%",
            Type = CommissionType.Product,
            ProductId = productId,
            Percentage = 10m,
            IsActive = true,
            Priority = 10,
            StartDate = DateTime.UtcNow.AddDays(-1)
        };

        _orders.Setup(r => r.GetByIdAsync(orderId, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        _orderItems
            .Setup(r => r.FindAsync(It.IsAny<Expression<Func<OrderItem, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Expression<Func<OrderItem, bool>> pred, CancellationToken _) =>
                new[] { item }.AsQueryable().Where(pred).ToList());
        _rules
            .Setup(r => r.FindAsync(It.IsAny<Expression<Func<CommissionRule, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Expression<Func<CommissionRule, bool>> pred, CancellationToken _) =>
                new[] { rule }.AsQueryable().Where(pred).ToList());
        _products.Setup(r => r.GetByIdAsync(productId, It.IsAny<CancellationToken>())).ReturnsAsync(product);
        _transactions
            .Setup(r => r.AddAsync(It.IsAny<CommissionTransaction>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateSut().CalculateForOrderAsync(orderId);

        result.Success.Should().BeTrue();
        result.Data.Should().Be(100m);
        _transactions.Verify(r => r.AddAsync(
            It.Is<CommissionTransaction>(t => t.Amount == 100m && t.Percentage == 10m),
            It.IsAny<CancellationToken>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CalculateForOrderAsync_falls_back_to_promotional_rule()
    {
        var orderId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var order = new Order { Id = orderId };
        var item = new OrderItem { Id = Guid.NewGuid(), OrderId = orderId, ProductId = productId, TotalPrice = 500m };
        var product = new Product { Id = productId, BrandId = Guid.NewGuid(), CategoryId = Guid.NewGuid() };
        var promo = new CommissionRule
        {
            Id = Guid.NewGuid(),
            Type = CommissionType.Promotional,
            Percentage = 5m,
            FixedAmount = 10m,
            IsActive = true,
            Priority = 1,
            StartDate = DateTime.UtcNow.AddDays(-1)
        };

        _orders.Setup(r => r.GetByIdAsync(orderId, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        _orderItems
            .Setup(r => r.FindAsync(It.IsAny<Expression<Func<OrderItem, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<OrderItem> { item });
        _rules
            .Setup(r => r.FindAsync(It.IsAny<Expression<Func<CommissionRule, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CommissionRule> { promo });
        _products.Setup(r => r.GetByIdAsync(productId, It.IsAny<CancellationToken>())).ReturnsAsync(product);
        _transactions
            .Setup(r => r.AddAsync(It.IsAny<CommissionTransaction>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateSut().CalculateForOrderAsync(orderId);

        // 500 * 5% + 10 = 35
        result.Data.Should().Be(35m);
    }
}
