using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using LuxeWear.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
public class CategoriesController : Controller
{
    private readonly ICategoryService _categoryService;
    private readonly IFileStorageService _fileStorage;

    public CategoriesController(ICategoryService categoryService, IFileStorageService fileStorage)
    {
        _categoryService = categoryService;
        _fileStorage = fileStorage;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var tree = await _categoryService.GetTreeAsync(cancellationToken);
        if (!tree.Success)
        {
            var all = await _categoryService.GetAllAsync(cancellationToken);
            return View(all.Data ?? Array.Empty<CategoryDto>());
        }

        ViewBag.Tree = tree.Data;
        var flat = await _categoryService.GetAllAsync(cancellationToken);
        return View(flat.Data ?? Array.Empty<CategoryDto>());
    }

    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        await LoadParentsAsync(cancellationToken);
        return View(new CategoryDto { IsActive = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CategoryDto model,
        IFormFile? imageFile,
        IFormFile? bannerFile,
        CancellationToken cancellationToken)
    {
        if (!await ApplyCategoryMediaAsync(model, imageFile, bannerFile, cancellationToken))
        {
            await LoadParentsAsync(cancellationToken);
            return View(model);
        }

        if (!ModelState.IsValid)
        {
            await LoadParentsAsync(cancellationToken);
            return View(model);
        }

        var result = await _categoryService.CreateAsync(model, cancellationToken);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            await LoadParentsAsync(cancellationToken);
            return View(model);
        }

        TempData["Success"] = result.Message ?? "Category created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var result = await _categoryService.GetByIdAsync(id, cancellationToken);
        if (!result.Success || result.Data is null)
        {
            TempData["Error"] = result.Message ?? "Category not found.";
            return RedirectToAction(nameof(Index));
        }

        await LoadParentsAsync(cancellationToken, id);
        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        CategoryDto model,
        IFormFile? imageFile,
        IFormFile? bannerFile,
        CancellationToken cancellationToken)
    {
        if (id != model.Id)
            return BadRequest();

        if (!await ApplyCategoryMediaAsync(model, imageFile, bannerFile, cancellationToken))
        {
            await LoadParentsAsync(cancellationToken, id);
            return View(model);
        }

        if (!ModelState.IsValid)
        {
            await LoadParentsAsync(cancellationToken, id);
            return View(model);
        }

        var result = await _categoryService.UpdateAsync(model, cancellationToken);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            await LoadParentsAsync(cancellationToken, id);
            return View(model);
        }

        TempData["Success"] = result.Message ?? "Category updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _categoryService.DeleteAsync(id, cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Message ?? (result.Success ? "Category deleted." : "Delete failed.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> ApplyCategoryMediaAsync(
        CategoryDto model,
        IFormFile? imageFile,
        IFormFile? bannerFile,
        CancellationToken cancellationToken)
    {
        var image = await BannerMediaHelper.TryUploadImageOrGifAsync(
            imageFile, _fileStorage, model.ImageUrl, cancellationToken, "catalog");
        if (!image.Success)
        {
            ModelState.AddModelError(nameof(model.ImageUrl), image.Error ?? "Image upload failed.");
            TempData["Error"] = image.Error;
            return false;
        }
        model.ImageUrl = image.Url;

        var banner = await BannerMediaHelper.TryUploadImageOrGifAsync(
            bannerFile, _fileStorage, model.BannerUrl, cancellationToken, "catalog");
        if (!banner.Success)
        {
            ModelState.AddModelError(nameof(model.BannerUrl), banner.Error ?? "Banner upload failed.");
            TempData["Error"] = banner.Error;
            return false;
        }
        model.BannerUrl = banner.Url;
        return true;
    }

    private async Task LoadParentsAsync(CancellationToken cancellationToken, Guid? excludeId = null)
    {
        var all = await _categoryService.GetAllAsync(cancellationToken);
        var parents = (all.Data ?? Array.Empty<CategoryDto>())
            .Where(c => excludeId is null || c.Id != excludeId)
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToList();
        ViewBag.ParentCategories = parents;
    }
}
