using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Entities.Orders;
using LuxeWear.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QRCoder;

namespace LuxeWear.Infrastructure.Services;

public class InvoicePdfService : IInvoicePdfService
{
    private static readonly string Charcoal = "#1A1A1A";
    private static readonly string Ivory = "#F8F5F0";
    private static readonly string Gold = "#C9A96E";
    private static readonly string Burgundy = "#4A0E1C";

    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<InvoicePdfService> _logger;

    public InvoicePdfService(
        ApplicationDbContext db,
        IWebHostEnvironment environment,
        ILogger<InvoicePdfService> logger)
    {
        _db = db;
        _environment = environment;
        _logger = logger;
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<byte[]> GeneratePdfAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await LoadOrderAsync(orderId, cancellationToken)
            ?? throw new InvalidOperationException($"Order {orderId} not found.");

        var invoice = order.Invoice
            ?? throw new InvalidOperationException($"Invoice for order {order.OrderNumber} not found.");

        var qrBytes = GenerateQrCode(invoice.QrCodeData ?? invoice.InvoiceNumber);
        return BuildDocument(order, invoice, qrBytes).GeneratePdf();
    }

    public async Task<string> GenerateAndSaveAsync(
        Guid orderId,
        string? outputDirectory = null,
        CancellationToken cancellationToken = default)
    {
        var order = await LoadOrderAsync(orderId, cancellationToken)
            ?? throw new InvalidOperationException($"Order {orderId} not found.");

        var invoice = order.Invoice
            ?? throw new InvalidOperationException($"Invoice for order {order.OrderNumber} not found.");

        var pdf = await GeneratePdfAsync(orderId, cancellationToken);

        var root = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
        var dir = outputDirectory ?? Path.Combine(root, "uploads", "invoices");
        Directory.CreateDirectory(dir);

        var fileName = $"{invoice.InvoiceNumber}.pdf";
        var fullPath = Path.Combine(dir, fileName);
        await File.WriteAllBytesAsync(fullPath, pdf, cancellationToken);

        var relative = $"/uploads/invoices/{fileName}";
        invoice.PdfPath = relative;
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Invoice PDF saved for {InvoiceNumber} at {Path}", invoice.InvoiceNumber, relative);
        return relative;
    }

    private async Task<Order?> LoadOrderAsync(Guid orderId, CancellationToken cancellationToken)
    {
        return await _db.Orders
            .Include(o => o.Items)
            .Include(o => o.Invoice)
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);
    }

    private static byte[] GenerateQrCode(string payload)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q);
        var qr = new PngByteQRCode(data);
        return qr.GetGraphic(8);
    }

    private static Document BuildDocument(Order order, Invoice invoice, byte[] qrBytes)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.PageColor(Ivory);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor(Charcoal));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(brand =>
                        {
                            brand.Item().Text("LUXEWEAR")
                                .FontSize(26)
                                .Bold()
                                .FontColor(Burgundy)
                                .LetterSpacing(0.12f);
                            brand.Item().Text("Fashion Couture Invoice")
                                .FontSize(11)
                                .FontColor(Gold);
                        });

                        row.ConstantItem(90).Height(90).Image(qrBytes);
                    });

                    col.Item().PaddingTop(12).LineHorizontal(1).LineColor(Gold);
                });

                page.Content().PaddingVertical(20).Column(col =>
                {
                    col.Spacing(14);

                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Text("INVOICE").FontSize(16).Bold().FontColor(Burgundy);
                            left.Item().Text($"Invoice #: {invoice.InvoiceNumber}").SemiBold();
                            left.Item().Text($"Order #: {order.OrderNumber}");
                            left.Item().Text($"Date: {invoice.InvoiceDate:dd MMM yyyy}");
                        });

                        row.RelativeItem().AlignRight().Column(right =>
                        {
                            right.Item().Text("Bill To").Bold().FontColor(Gold);
                            right.Item().Text(order.BillingAddressJson ?? order.UserId).FontSize(9);
                        });
                    });

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(1.2f);
                            columns.RelativeColumn(0.8f);
                            columns.RelativeColumn(1.2f);
                            columns.RelativeColumn(1.2f);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Element(HeaderCell).Text("Item");
                            header.Cell().Element(HeaderCell).Text("SKU");
                            header.Cell().Element(HeaderCell).AlignRight().Text("Qty");
                            header.Cell().Element(HeaderCell).AlignRight().Text("Price");
                            header.Cell().Element(HeaderCell).AlignRight().Text("Total");
                        });

                        foreach (var item in order.Items)
                        {
                            var label = item.ProductName;
                            if (!string.IsNullOrWhiteSpace(item.Size) || !string.IsNullOrWhiteSpace(item.Color))
                                label += $" ({item.Size}{(string.IsNullOrWhiteSpace(item.Size) || string.IsNullOrWhiteSpace(item.Color) ? "" : " / ")}{item.Color})";

                            table.Cell().Element(BodyCell).Text(label);
                            table.Cell().Element(BodyCell).Text(item.Sku);
                            table.Cell().Element(BodyCell).AlignRight().Text(item.Quantity.ToString());
                            table.Cell().Element(BodyCell).AlignRight().Text($"{item.UnitPrice:N2}");
                            table.Cell().Element(BodyCell).AlignRight().Text($"{item.TotalPrice:N2}");
                        }
                    });

                    col.Item().AlignRight().Width(220).Column(totals =>
                    {
                        totals.Spacing(4);
                        totals.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Subtotal");
                            r.ConstantItem(90).AlignRight().Text($"{invoice.SubTotal:N2}");
                        });
                        totals.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Discount");
                            r.ConstantItem(90).AlignRight().Text($"-{invoice.DiscountTotal:N2}");
                        });
                        totals.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Shipping");
                            r.ConstantItem(90).AlignRight().Text($"{invoice.ShippingTotal:N2}");
                        });
                        totals.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Tax");
                            r.ConstantItem(90).AlignRight().Text($"{invoice.TaxTotal:N2}");
                        });
                        totals.Item().PaddingTop(6).LineHorizontal(1).LineColor(Gold);
                        totals.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Grand Total").Bold().FontColor(Burgundy);
                            r.ConstantItem(90).AlignRight().Text($"{invoice.GrandTotal:N2}").Bold().FontColor(Burgundy);
                        });
                    });

                    col.Item().PaddingTop(20).Text("Thank you for shopping with LuxeWear. Wear the extraordinary.")
                        .Italic()
                        .FontColor(Charcoal)
                        .FontSize(9);
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("LuxeWear · ").FontColor(Gold);
                    text.Span("Page ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        });

        static IContainer HeaderCell(IContainer container) =>
            container.Background(Charcoal).Padding(6).DefaultTextStyle(x => x.FontColor(Ivory).SemiBold());

        static IContainer BodyCell(IContainer container) =>
            container.BorderBottom(0.5f).BorderColor("#E6E0D6").PaddingVertical(6).PaddingHorizontal(4);
    }
}
