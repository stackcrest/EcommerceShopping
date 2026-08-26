using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
public class InventoryController : Controller
{
    private readonly IProductService _productService;
    private readonly IInventoryService _inventoryService;

    public InventoryController(IProductService productService, IInventoryService inventoryService)
    {
        _productService = productService;
        _inventoryService = inventoryService;
    }

    public async Task<IActionResult> Index(int page = 1, string? search = null, bool lowStockOnly = false, CancellationToken cancellationToken = default)
    {
        var lowStock = await _inventoryService.GetLowStockAsync(cancellationToken);
        ViewBag.LowStock = lowStock.Data ?? Array.Empty<ProductListDto>();
        ViewBag.LowStockCount = lowStock.Data?.Count ?? 0;
        ViewBag.Search = search;
        ViewBag.LowStockOnly = lowStockOnly;

        if (lowStockOnly)
        {
            var items = (lowStock.Data ?? Array.Empty<ProductListDto>()).AsEnumerable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                items = items.Where(p =>
                    p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    p.Sku.Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            var list = items.ToList();
            return View(PagedResult<ProductListDto>.Create(list, list.Count, 1, Math.Max(list.Count, 1)));
        }

        var result = await _productService.GetFilteredAsync(new ProductFilterDto
        {
            Page = page,
            PageSize = 25,
            Search = search,
            SortBy = "name"
        }, cancellationToken);

        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdjustStock(Guid productId, Guid? variantId, int quantityDelta, string? notes, CancellationToken cancellationToken)
    {
        if (quantityDelta == 0)
        {
            TempData["Error"] = "Quantity delta cannot be zero.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _inventoryService.AdjustStockAsync(productId, variantId, quantityDelta, notes, cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Message ?? (result.Success ? "Stock adjusted." : "Adjustment failed.");
        return RedirectToAction(nameof(Index));
    }
}
