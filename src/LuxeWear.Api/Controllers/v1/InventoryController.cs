using Asp.Versioning;
using LuxeWear.Api.Extensions;
using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Api.Controllers.v1;

[ApiController]
[ApiVersion("1.0")]
[Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
[Route("api/v{version:apiVersion}/[controller]")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventory;

    public InventoryController(IInventoryService inventory) => _inventory = inventory;

    [HttpGet("low-stock")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ProductListDto>>>> LowStock(
        CancellationToken cancellationToken)
        => this.ToActionResult(await _inventory.GetLowStockAsync(cancellationToken));

    [HttpPost("adjust")]
    public async Task<ActionResult<ApiResponse>> Adjust(
        [FromBody] AdjustStockRequest request,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _inventory.AdjustStockAsync(
            request.ProductId, request.VariantId, request.QuantityDelta, request.Notes, cancellationToken));
}

public class AdjustStockRequest
{
    public Guid ProductId { get; set; }
    public Guid? VariantId { get; set; }
    public int QuantityDelta { get; set; }
    public string? Notes { get; set; }
}
