namespace LuxeWear.Application.Options;

public class StoreSettings
{
    public const string SectionName = "StoreSettings";

    /// <summary>GST-style tax percentage applied to (subtotal - discount).</summary>
    public decimal TaxPercentage { get; set; } = 18m;

    /// <summary>Flat shipping fee when order is below FreeShippingThreshold.</summary>
    public decimal ShippingFee { get; set; } = 99m;

    /// <summary>Orders at or above this subtotal (after discount) get free shipping.</summary>
    public decimal FreeShippingThreshold { get; set; } = 999m;

    /// <summary>Per-item gift wrap fee.</summary>
    public decimal GiftWrapFee { get; set; } = 49m;

    public string InvoiceNumberPrefix { get; set; } = "INV";
    public string OrderNumberPrefix { get; set; } = "LW";
}
