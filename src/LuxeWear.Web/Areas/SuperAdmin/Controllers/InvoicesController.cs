using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class InvoicesController : Controller
{
    private readonly IOrderService _orderService;
    private readonly IInvoiceService _invoiceService;
    private readonly IInvoicePdfService _invoicePdfService;

    public InvoicesController(
        IOrderService orderService,
        IInvoiceService invoiceService,
        IInvoicePdfService invoicePdfService)
    {
        _orderService = orderService;
        _invoiceService = invoiceService;
        _invoicePdfService = invoicePdfService;
    }

    public async Task<IActionResult> Index(int page = 1, CancellationToken cancellationToken = default)
    {
        var orders = await _orderService.GetAllAsync(page, 25, cancellationToken);
        return View(orders.Data);
    }

    public async Task<IActionResult> Download(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await _orderService.GetByIdAsync(orderId, cancellationToken);
        if (!order.Success || order.Data is null)
            return NotFound();

        var invoice = await _invoiceService.GetByOrderIdAsync(orderId, cancellationToken);
        if (!invoice.Success || invoice.Data is null)
            invoice = await _invoiceService.GenerateAsync(orderId, cancellationToken);

        try
        {
            var pdf = await _invoicePdfService.GeneratePdfAsync(orderId, cancellationToken);
            return File(pdf, "application/pdf", $"{invoice.Data?.InvoiceNumber ?? order.Data.OrderNumber}.pdf");
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"PDF generation failed: {ex.Message}";
            return RedirectToAction(nameof(Index));
        }
    }
}
