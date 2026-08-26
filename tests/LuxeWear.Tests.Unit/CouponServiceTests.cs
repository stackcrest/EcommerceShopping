using System.Linq.Expressions;
using FluentAssertions;
using LuxeWear.Application.Services;
using LuxeWear.Domain.Entities.Marketing;
using LuxeWear.Domain.Enums;
using LuxeWear.Domain.Interfaces;
using Moq;

namespace LuxeWear.Tests.Unit;

public class CouponServiceTests
{
    private readonly Mock<IRepository<Coupon>> _coupons = new();
    private readonly Mock<IRepository<CouponUsage>> _usages = new();
    private readonly Mock<IUnitOfWork> _uow = new();

    private CouponService CreateSut() => new(_coupons.Object, _usages.Object, _uow.Object);

    private void SetupCoupons(params Coupon[] coupons)
    {
        _coupons
            .Setup(r => r.FindAsync(It.IsAny<Expression<Func<Coupon, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Expression<Func<Coupon, bool>> predicate, CancellationToken _) =>
                coupons.AsQueryable().Where(predicate).ToList());
    }

    [Fact]
    public async Task ValidateAndApplyAsync_fails_when_code_missing()
    {
        var result = await CreateSut().ValidateAndApplyAsync("  ", null, 500m);

        result.Success.Should().BeFalse();
        result.Message.Should().Contain("required");
    }

    [Fact]
    public async Task ValidateAndApplyAsync_returns_invalid_when_not_found()
    {
        SetupCoupons();

        var result = await CreateSut().ValidateAndApplyAsync("MISSING", null, 500m);

        result.Success.Should().BeTrue();
        result.Data!.IsValid.Should().BeFalse();
        result.Data.Message.Should().Contain("not found");
    }

    [Fact]
    public async Task ValidateAndApplyAsync_rejects_below_minimum()
    {
        SetupCoupons(ActiveCoupon("SAVE10", CouponType.Percentage, 10m, minimum: 1000m));

        var result = await CreateSut().ValidateAndApplyAsync("save10", null, 500m);

        result.Data!.IsValid.Should().BeFalse();
        result.Data.Message.Should().Contain("Minimum");
    }

    [Fact]
    public async Task ValidateAndApplyAsync_calculates_percentage_discount_with_cap()
    {
        SetupCoupons(ActiveCoupon("PCT20", CouponType.Percentage, 20m, maxDiscount: 150m));

        var result = await CreateSut().ValidateAndApplyAsync("PCT20", null, 2000m);

        result.Data!.IsValid.Should().BeTrue();
        result.Data.DiscountAmount.Should().Be(150m); // 400 capped to 150
    }

    [Fact]
    public async Task ValidateAndApplyAsync_calculates_fixed_amount()
    {
        SetupCoupons(ActiveCoupon("FLAT100", CouponType.FixedAmount, 100m));

        var result = await CreateSut().ValidateAndApplyAsync("FLAT100", null, 80m);

        result.Data!.IsValid.Should().BeTrue();
        result.Data.DiscountAmount.Should().Be(80m);
    }

    [Fact]
    public async Task ValidateAndApplyAsync_rejects_usage_limit()
    {
        var coupon = ActiveCoupon("ONCE", CouponType.FixedAmount, 50m);
        coupon.UsageLimit = 1;
        coupon.UsageCount = 1;
        SetupCoupons(coupon);

        var result = await CreateSut().ValidateAndApplyAsync("ONCE", null, 200m);

        result.Data!.IsValid.Should().BeFalse();
        result.Data.Message.Should().Contain("usage limit");
    }

    private static Coupon ActiveCoupon(
        string code,
        CouponType type,
        decimal value,
        decimal minimum = 0m,
        decimal? maxDiscount = null) =>
        new()
        {
            Code = code,
            Type = type,
            Value = value,
            MinimumOrderAmount = minimum,
            MaximumDiscount = maxDiscount,
            IsActive = true,
            StartDate = DateTime.UtcNow.AddDays(-1),
            EndDate = DateTime.UtcNow.AddDays(30),
            PerUserLimit = 0
        };
}
