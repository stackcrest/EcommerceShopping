using FluentAssertions;
using LuxeWear.Application.Common;
using LuxeWear.Application.Options;

namespace LuxeWear.Tests.Unit;

public class CartTotalsCalculatorTests
{
    private static StoreSettings DefaultSettings => new()
    {
        TaxPercentage = 18m,
        ShippingFee = 99m,
        FreeShippingThreshold = 999m,
        GiftWrapFee = 49m
    };

    [Fact]
    public void Calculate_applies_tax_on_taxable_amount()
    {
        var totals = CartTotalsCalculator.Calculate(1000m, discount: 100m, giftWrapItemCount: 0, DefaultSettings);

        totals.SubTotal.Should().Be(1000m);
        totals.Discount.Should().Be(100m);
        totals.Tax.Should().Be(162m); // 900 * 0.18
        totals.Shipping.Should().Be(99m); // taxable 900 < 999
        totals.GiftWrap.Should().Be(0m);
        totals.Total.Should().Be(900m + 162m + 99m);
    }

    [Fact]
    public void Calculate_waives_shipping_when_threshold_met()
    {
        var totals = CartTotalsCalculator.Calculate(2000m, discount: 0m, giftWrapItemCount: 0, DefaultSettings);

        totals.Shipping.Should().Be(0m);
        totals.Tax.Should().Be(360m);
        totals.Total.Should().Be(2360m);
    }

    [Fact]
    public void Calculate_includes_gift_wrap_per_item()
    {
        var totals = CartTotalsCalculator.Calculate(500m, discount: 0m, giftWrapItemCount: 3, DefaultSettings);

        totals.GiftWrap.Should().Be(147m);
        totals.Shipping.Should().Be(99m);
        totals.Total.Should().Be(500m + 90m + 99m + 147m);
    }

    [Fact]
    public void Calculate_clamps_taxable_to_zero_when_discount_exceeds_subtotal()
    {
        var totals = CartTotalsCalculator.Calculate(100m, discount: 150m, giftWrapItemCount: 0, DefaultSettings);

        totals.Tax.Should().Be(0m);
        totals.Shipping.Should().Be(99m); // taxable 0 < threshold
        totals.Total.Should().Be(99m);
    }

    [Fact]
    public void Calculate_free_shipping_uses_post_discount_amount()
    {
        var settings = DefaultSettings;
        settings.FreeShippingThreshold = 1000m;

        var below = CartTotalsCalculator.Calculate(1100m, discount: 200m, giftWrapItemCount: 0, settings);
        var at = CartTotalsCalculator.Calculate(1100m, discount: 100m, giftWrapItemCount: 0, settings);

        below.Shipping.Should().Be(99m); // taxable 900
        at.Shipping.Should().Be(0m);     // taxable 1000
    }
}
