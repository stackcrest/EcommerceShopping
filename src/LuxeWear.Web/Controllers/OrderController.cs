using System.Security.Claims;
using LuxeWear.Application.DTOs.Shopping;
using LuxeWear.Application.Interfaces;
using LuxeWear.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Controllers;

[Authorize]
public class OrderController : Controller
{
    private readonly IOrderService _orderService;
    private readonly IInvoiceService _invoiceService;
    private readonly IInvoicePdfService _invoicePdfService;
    private readonly ICartService _cartService;

    public OrderController(
        IOrderService orderService,
        IInvoiceService invoiceService,
        IInvoicePdfService invoicePdfService,
        ICartService cartService)
    {
        _orderService = orderService;
        _invoiceService = invoiceService;
        _invoicePdfService = invoicePdfService;
        _cartService = cartService;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index(int page = 1, CancellationToken cancellationToken = default)
    {
        var result = await _orderService.GetUserOrdersAsync(UserId, page, 20, cancellationToken);
        return View(result.Data);
    }

    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var result = await _orderService.GetByIdAsync(id, cancellationToken);
        if (!result.Success || result.Data is null || result.Data.UserId != UserId)
            return NotFound();

        return View(result.Data);
    }

    public async Task<IActionResult> Track(string? orderNumber, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
            return View();

        var result = await _orderService.GetByOrderNumberAsync(orderNumber.Trim(), cancellationToken);
        if (!result.Success || result.Data is null || result.Data.UserId != UserId)
        {
            ViewBag.Error = "Order not found.";
            return View();
        }

        return View(result.Data);
    }

    public async Task<IActionResult> Invoice(Guid id, CancellationToken cancellationToken)
    {
        var order = await _orderService.GetByIdAsync(id, cancellationToken);
        if (!order.Success || order.Data is null || order.Data.UserId != UserId)
            return NotFound();

        var invoice = await _invoiceService.GetByOrderIdAsync(id, cancellationToken);
        if (!invoice.Success || invoice.Data is null)
            invoice = await _invoiceService.GenerateAsync(id, cancellationToken);

        try
        {
            var pdf = await _invoicePdfService.GeneratePdfAsync(id, cancellationToken);
            return File(pdf, "application/pdf", $"{invoice.Data?.InvoiceNumber ?? order.Data.OrderNumber}.pdf");
        }
        catch
        {
            return View(invoice.Data);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(Guid id, string? reason, CancellationToken cancellationToken)
    {
        var result = await _orderService.CancelAsync(id, UserId, reason, false, cancellationToken);
        TempData["Toast"] = result.Success ? "Order cancelled." : result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reorder(Guid id, CancellationToken cancellationToken)
    {
        var order = await _orderService.GetByIdAsync(id, cancellationToken);
        if (!order.Success || order.Data is null || order.Data.UserId != UserId)
            return NotFound();

        var sessionId = CartSessionHelper.GetOrCreateSessionId(HttpContext);
        foreach (var item in order.Data.Items)
        {
            await _cartService.AddItemAsync(UserId, new AddToCartDto
            {
                ProductId = item.ProductId,
                ProductVariantId = item.ProductVariantId,
                Quantity = item.Quantity,
                SessionId = sessionId
            }, cancellationToken);
        }

        TempData["Toast"] = "Items added to your bag.";
        return RedirectToAction("Index", "Cart");
    }
}
