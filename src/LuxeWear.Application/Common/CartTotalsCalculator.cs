using LuxeWear.Application.Options;

namespace LuxeWear.Application.Common;

public static class CartTotalsCalculator
{
    public static CartTotals Calculate(
        decimal subTotal,
        decimal discount,
        int giftWrapItemCount,
        StoreSettings settings)
    {
        var taxable = Math.Max(0, subTotal - discount);
        var tax = Math.Round(taxable * (settings.TaxPercentage / 100m), 2, MidpointRounding.AwayFromZero);
        var shipping = taxable >= settings.FreeShippingThreshold ? 0m : settings.ShippingFee;
        var giftWrap = giftWrapItemCount * settings.GiftWrapFee;
        var total = taxable + tax + shipping + giftWrap;

        return new CartTotals(subTotal, discount, tax, shipping, giftWrap, total);
    }
}

public sealed record CartTotals(
    decimal SubTotal,
    decimal Discount,
    decimal Tax,
    decimal Shipping,
    decimal GiftWrap,
    decimal Total);
