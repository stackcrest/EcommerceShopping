using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Controllers;

public class BrandController : Controller
{
    private readonly IBrandService _brandService;
    private readonly IProductService _productService;

    public BrandController(IBrandService brandService, IProductService productService)
    {
        _brandService = brandService;
        _productService = productService;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var result = await _brandService.GetAllAsync(true, cancellationToken);
        return View(result.Data ?? Array.Empty<BrandDto>());
    }

    public async Task<IActionResult> Details(string slug, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return NotFound();

        var brand = await _brandService.GetBySlugAsync(slug, cancellationToken);
        if (!brand.Success || brand.Data is null)
            return NotFound();

        var products = await _productService.GetFilteredAsync(new ProductFilterDto
        {
            BrandId = brand.Data.Id,
            Page = 1,
            PageSize = 24
        }, cancellationToken);

        ViewBag.Products = products.Data;
        return View(brand.Data);
    }
}
