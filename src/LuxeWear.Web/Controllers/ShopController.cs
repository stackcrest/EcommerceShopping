using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Controllers;

public class ShopController : Controller
{
    private readonly IProductService _productService;
    private readonly ICategoryService _categoryService;
    private readonly IBrandService _brandService;
    private readonly ICollectionService _collectionService;

    public ShopController(
        IProductService productService,
        ICategoryService categoryService,
        IBrandService brandService,
        ICollectionService collectionService)
    {
        _productService = productService;
        _categoryService = categoryService;
        _brandService = brandService;
        _collectionService = collectionService;
    }

    public async Task<IActionResult> Index(ProductFilterDto filter, CancellationToken cancellationToken)
    {
        return await RenderCatalogAsync(filter, cancellationToken);
    }

    public async Task<IActionResult> Category(string slug, ProductFilterDto filter, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return NotFound();

        var category = await _categoryService.GetBySlugAsync(slug, cancellationToken);
        if (!category.Success || category.Data is null)
            return NotFound();

        filter.CategoryId = category.Data.Id;
        ViewBag.PageHeading = category.Data.Name;
        ViewBag.PageSlug = category.Data.Slug;
        ViewBag.CatalogMode = "category";
        return await RenderCatalogAsync(filter, cancellationToken);
    }

    public async Task<IActionResult> Collection(string slug, ProductFilterDto filter, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return NotFound();

        var collection = await _collectionService.GetBySlugAsync(slug, cancellationToken);
        if (collection.Success && collection.Data is not null)
        {
            filter.CollectionId = collection.Data.Id;
            ViewBag.PageHeading = collection.Data.Name;
            ViewBag.PageSlug = collection.Data.Slug;
            ViewBag.CatalogMode = "collection";
            return await RenderCatalogAsync(filter, cancellationToken);
        }

        // Fallback: treat collection slug as a category slug (seeded category shortcuts).
        var category = await _categoryService.GetBySlugAsync(slug, cancellationToken);
        if (!category.Success || category.Data is null)
            return NotFound();

        filter.CategoryId = category.Data.Id;
        ViewBag.PageHeading = category.Data.Name;
        ViewBag.PageSlug = category.Data.Slug;
        ViewBag.CatalogMode = "collection";
        return await RenderCatalogAsync(filter, cancellationToken);
    }

    public async Task<IActionResult> Details(string slug, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return NotFound();

        var result = await _productService.GetBySlugAsync(slug, cancellationToken);
        if (!result.Success || result.Data is null)
            return NotFound();

        var related = await _productService.GetRelatedAsync(result.Data.Id, 8, cancellationToken);
        result.Data.RelatedProducts = related.Data?.ToList() ?? new List<ProductListDto>();
        return View(result.Data);
    }

    public async Task<IActionResult> QuickView(string slug, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return NotFound();

        var result = await _productService.GetBySlugAsync(slug, cancellationToken);
        if (!result.Success || result.Data is null)
            return NotFound();

        return PartialView("_QuickView", result.Data);
    }

    public async Task<IActionResult> Search(string? q, CancellationToken cancellationToken)
    {
        var filter = new ProductFilterDto { Search = q, Page = 1, PageSize = 24 };
        var products = await _productService.GetFilteredAsync(filter, cancellationToken);
        ViewBag.Query = q;
        return View(products.Data);
    }

    private async Task<IActionResult> RenderCatalogAsync(ProductFilterDto filter, CancellationToken cancellationToken)
    {
        filter.Page = filter.Page < 1 ? 1 : filter.Page;
        filter.PageSize = filter.PageSize < 1 ? 12 : filter.PageSize;

        var products = await _productService.GetFilteredAsync(filter, cancellationToken);
        var categories = await _categoryService.GetTreeAsync(cancellationToken);
        var brands = await _brandService.GetAllAsync(true, cancellationToken);

        ViewBag.Filter = filter;
        ViewBag.Categories = categories.Data ?? Array.Empty<CategoryTreeDto>();
        ViewBag.Brands = brands.Data ?? Array.Empty<BrandDto>();

        return View("Index", products.Data);
    }
}
