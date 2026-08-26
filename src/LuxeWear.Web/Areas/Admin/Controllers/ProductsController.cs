using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LuxeWear.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
public class ProductsController : Controller
{
    private readonly IProductService _productService;
    private readonly IBrandService _brandService;
    private readonly ICategoryService _categoryService;

    public ProductsController(
        IProductService productService,
        IBrandService brandService,
        ICategoryService categoryService)
    {
        _productService = productService;
        _brandService = brandService;
        _categoryService = categoryService;
    }

    public async Task<IActionResult> Index(int page = 1, string? search = null, CancellationToken cancellationToken = default)
    {
        var result = await _productService.GetFilteredAsync(new ProductFilterDto
        {
            Page = page,
            PageSize = 25,
            Search = search
        }, cancellationToken);

        ViewBag.Search = search;
        return View(result.Data);
    }

    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        await LoadLookupsAsync(cancellationToken);
        return View(new ProductCreateDto { IsActive = true, LowStockThreshold = 5 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductCreateDto model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await LoadLookupsAsync(cancellationToken);
            return View(model);
        }

        var result = await _productService.CreateAsync(model, cancellationToken);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            await LoadLookupsAsync(cancellationToken);
            return View(model);
        }

        TempData["Success"] = result.Message ?? "Product created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var result = await _productService.GetByIdAsync(id, cancellationToken);
        if (!result.Success || result.Data is null)
        {
            TempData["Error"] = result.Message ?? "Product not found.";
            return RedirectToAction(nameof(Index));
        }

        await LoadLookupsAsync(cancellationToken);
        var p = result.Data;
        var model = new ProductUpdateDto
        {
            Id = p.Id,
            Name = p.Name,
            Slug = p.Slug,
            ShortDescription = p.ShortDescription,
            Description = p.Description,
            Features = p.Features,
            Specifications = p.Specifications,
            Sku = p.Sku,
            BrandId = p.BrandId,
            CategoryId = p.CategoryId,
            CollectionId = p.CollectionId,
            BasePrice = p.BasePrice,
            SalePrice = p.SalePrice,
            StockQuantity = p.StockQuantity,
            Material = p.Material,
            CareInstructions = p.CareInstructions,
            Gender = p.Gender,
            IsActive = p.IsActive,
            IsFeatured = p.IsFeatured,
            IsNewArrival = p.IsNewArrival,
            MetaTitle = p.MetaTitle,
            MetaDescription = p.MetaDescription,
            Images = p.Images,
            Variants = p.Variants
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, ProductUpdateDto model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
        {
            await LoadLookupsAsync(cancellationToken);
            return View(model);
        }

        var result = await _productService.UpdateAsync(model, cancellationToken);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            await LoadLookupsAsync(cancellationToken);
            return View(model);
        }

        TempData["Success"] = result.Message ?? "Product updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _productService.DeleteAsync(id, cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Message ?? (result.Success ? "Product deleted." : "Delete failed.");
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadLookupsAsync(CancellationToken cancellationToken)
    {
        var brands = await _brandService.GetAllAsync(activeOnly: false, cancellationToken);
        var categories = await _categoryService.GetAllAsync(cancellationToken);

        ViewBag.Brands = new SelectList(
            brands.Data ?? Array.Empty<BrandDto>(),
            nameof(BrandDto.Id),
            nameof(BrandDto.Name));
        ViewBag.Categories = new SelectList(
            categories.Data ?? Array.Empty<CategoryDto>(),
            nameof(CategoryDto.Id),
            nameof(CategoryDto.Name));
    }
}
