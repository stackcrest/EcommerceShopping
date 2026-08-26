using System.Security.Claims;
using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Orders;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using LuxeWear.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
public class OrdersController : Controller
{
    private readonly IOrderService _orderService;
    private readonly IInvoiceService _invoiceService;
    private readonly IInvoicePdfService _invoicePdfService;

    public OrdersController(
        IOrderService orderService,
        IInvoiceService invoiceService,
        IInvoicePdfService invoicePdfService)
    {
        _orderService = orderService;
        _invoiceService = invoiceService;
        _invoicePdfService = invoicePdfService;
    }

    public async Task<IActionResult> Index(int page = 1, string? search = null, string? status = null, CancellationToken cancellationToken = default)
    {
        var result = await _orderService.GetAllAsync(1, 100, cancellationToken);
        var items = (result.Data?.Items ?? Array.Empty<OrderDto>()).AsEnumerable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            items = items.Where(o =>
                o.OrderNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                o.UserId.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<OrderStatus>(status, true, out var statusEnum))
            items = items.Where(o => o.Status == statusEnum);

        var filtered = items.ToList();
        var pageSize = 25;
        page = page < 1 ? 1 : page;
        var paged = filtered.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        ViewBag.Search = search;
        ViewBag.StatusFilter = status;
        ViewBag.PendingCount = filtered.Count(o => o.Status == OrderStatus.Placed);
        ViewBag.ProcessingCount = filtered.Count(o => o.Status is OrderStatus.Processing or OrderStatus.PaymentReceived or OrderStatus.Packed);
        ViewBag.ShippedCount = filtered.Count(o => o.Status is OrderStatus.Shipped or OrderStatus.OutForDelivery);
        ViewBag.DeliveredCount = filtered.Count(o => o.Status == OrderStatus.Delivered);
        ViewBag.CancelledCount = filtered.Count(o => o.Status is OrderStatus.Cancelled or OrderStatus.Returned or OrderStatus.Refunded);

        return View(PagedResult<OrderDto>.Create(paged, filtered.Count, page, pageSize));
    }

    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var result = await _orderService.GetByIdAsync(id, cancellationToken);
        if (!result.Success || result.Data is null)
        {
            TempData["Error"] = result.Message ?? "Order not found.";
            return RedirectToAction(nameof(Index));
        }

        return View(result.Data);
    }

    public async Task<IActionResult> Invoice(Guid id, CancellationToken cancellationToken)
    {
        var order = await _orderService.GetByIdAsync(id, cancellationToken);
        if (!order.Success || order.Data is null)
        {
            TempData["Error"] = "Order not found.";
            return RedirectToAction(nameof(Index));
        }

        var invoice = await _invoiceService.GetByOrderIdAsync(id, cancellationToken);
        if (!invoice.Success || invoice.Data is null)
            invoice = await _invoiceService.GenerateAsync(id, cancellationToken);

        try
        {
            var pdf = await _invoicePdfService.GeneratePdfAsync(id, cancellationToken);
            return File(pdf, "application/pdf", $"{invoice.Data?.InvoiceNumber ?? order.Data.OrderNumber}.pdf");
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Unable to generate invoice PDF: {ex.Message}";
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(Guid orderId, OrderStatus status, string? notes, CancellationToken cancellationToken)
    {
        var changedBy = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "Admin";
        var result = await _orderService.UpdateStatusAsync(new OrderStatusUpdateDto
        {
            OrderId = orderId,
            Status = status,
            Notes = string.IsNullOrWhiteSpace(notes) ? "Updated by admin" : notes,
            AdminOverride = true
        }, changedBy, cancellationToken);

        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? "Status updated."
            : result.Message;

        var referer = Request.Headers.Referer.ToString();
        if (referer.Contains("/Details/", StringComparison.OrdinalIgnoreCase))
            return RedirectToAction(nameof(Details), new { id = orderId });

        return RedirectToAction(nameof(Index));
    }
}