using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.Interfaces;
using LuxeWear.Web.Helpers;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Controllers;

public class CompareController : Controller
{
    private readonly IProductService _productService;

    public CompareController(IProductService productService)
    {
        _productService = productService;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var ids = CartSessionHelper.GetCompareIds(HttpContext);
        var products = new List<ProductDetailDto>();
        foreach (var id in ids)
        {
            var result = await _productService.GetByIdAsync(id, cancellationToken);
            if (result.Success && result.Data is not null)
                products.Add(result.Data);
        }

        return View(products);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Add(Guid productId)
    {
        var ids = CartSessionHelper.GetCompareIds(HttpContext);
        if (!ids.Contains(productId) && ids.Count < 4)
            ids.Add(productId);
        CartSessionHelper.SetCompareIds(HttpContext, ids);

        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return Json(new { success = true, count = ids.Count });

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(Guid productId)
    {
        var ids = CartSessionHelper.GetCompareIds(HttpContext);
        ids.Remove(productId);
        CartSessionHelper.SetCompareIds(HttpContext, ids);
        return RedirectToAction(nameof(Index));
    }
}
