using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Orders;

public class Invoice : BaseEntity
{
    public Guid OrderId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; } = DateTime.UtcNow;
    public string? QrCodeData { get; set; }
    public string? PdfPath { get; set; }
    public string? CompanyDetailsJson { get; set; }
    public decimal SubTotal { get; set; }
    public decimal TaxTotal { get; set; }
    public decimal ShippingTotal { get; set; }
    public decimal DiscountTotal { get; set; }
    public decimal GrandTotal { get; set; }
    public bool IsEmailed { get; set; }

    public Order? Order { get; set; }
}
