using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using LuxeWear.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
public class CollectionsController : Controller
{
    private readonly ICollectionService _collectionService;
    private readonly IFileStorageService _fileStorage;

    public CollectionsController(ICollectionService collectionService, IFileStorageService fileStorage)
    {
        _collectionService = collectionService;
        _fileStorage = fileStorage;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var result = await _collectionService.GetAllAsync(activeOnly: false, cancellationToken);
        return View(result.Data ?? Array.Empty<CollectionDto>());
    }

    public IActionResult Create() => View(new CollectionDto { IsActive = true, IsFeatured = true });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CollectionDto model,
        IFormFile? imageFile,
        IFormFile? bannerFile,
        CancellationToken cancellationToken)
    {
        if (!await ApplyCollectionMediaAsync(model, imageFile, bannerFile, cancellationToken))
            return View(model);

        if (!ModelState.IsValid)
            return View(model);

        var result = await _collectionService.CreateAsync(model, cancellationToken);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return View(model);
        }

        TempData["Success"] = result.Message ?? "Collection created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var result = await _collectionService.GetByIdAsync(id, cancellationToken);
        if (!result.Success || result.Data is null)
        {
            TempData["Error"] = result.Message ?? "Collection not found.";
            return RedirectToAction(nameof(Index));
        }

        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        CollectionDto model,
        IFormFile? imageFile,
        IFormFile? bannerFile,
        CancellationToken cancellationToken)
    {
        if (id != model.Id)
            return BadRequest();

        if (!await ApplyCollectionMediaAsync(model, imageFile, bannerFile, cancellationToken))
            return View(model);

        if (!ModelState.IsValid)
            return View(model);

        var result = await _collectionService.UpdateAsync(model, cancellationToken);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return View(model);
        }

        TempData["Success"] = result.Message ?? "Collection updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _collectionService.DeleteAsync(id, cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Message ?? (result.Success ? "Collection deleted." : "Delete failed.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> ApplyCollectionMediaAsync(
        CollectionDto model,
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
}
