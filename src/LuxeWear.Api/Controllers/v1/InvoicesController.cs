using Asp.Versioning;
using LuxeWear.Api.Extensions;
using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Orders;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Api.Controllers.v1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/[controller]")]
public class InvoicesController : ControllerBase
{
    private readonly IInvoiceService _invoices;
    private readonly IInvoicePdfService _pdf;

    public InvoicesController(IInvoiceService invoices, IInvoicePdfService pdf)
    {
        _invoices = invoices;
        _pdf = pdf;
    }

    [HttpGet("order/{orderId:guid}")]
    public async Task<ActionResult<ApiResponse<InvoiceDto>>> GetByOrder(
        Guid orderId,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _invoices.GetByOrderIdAsync(orderId, cancellationToken));

    [HttpPost("order/{orderId:guid}/generate")]
    public async Task<ActionResult<ApiResponse<InvoiceDto>>> Generate(
        Guid orderId,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _invoices.GenerateAsync(orderId, cancellationToken));

    [HttpGet("{invoiceNumber}")]
    public async Task<ActionResult<ApiResponse<InvoiceDto>>> GetByNumber(
        string invoiceNumber,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _invoices.GetByInvoiceNumberAsync(invoiceNumber, cancellationToken));

    [HttpGet("order/{orderId:guid}/download")]
    public async Task<IActionResult> Download(Guid orderId, CancellationToken cancellationToken)
    {
        var bytes = await _pdf.GeneratePdfAsync(orderId, cancellationToken);
        return File(bytes, "application/pdf", $"invoice-{orderId:N}.pdf");
    }
}
