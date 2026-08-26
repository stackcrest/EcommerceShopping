using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using LuxeWear.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
public class BrandsController : Controller
{
    private readonly IBrandService _brandService;
    private readonly IFileStorageService _fileStorage;

    public BrandsController(IBrandService brandService, IFileStorageService fileStorage)
    {
        _brandService = brandService;
        _fileStorage = fileStorage;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var result = await _brandService.GetAllAsync(activeOnly: false, cancellationToken);
        return View(result.Data ?? Array.Empty<BrandDto>());
    }

    public IActionResult Create() => View(new BrandDto { IsActive = true });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        BrandDto model,
        IFormFile? logoFile,
        IFormFile? bannerFile,
        CancellationToken cancellationToken)
    {
        if (!await ApplyBrandMediaAsync(model, logoFile, bannerFile, cancellationToken))
            return View(model);

        if (!ModelState.IsValid)
            return View(model);

        var result = await _brandService.CreateAsync(model, cancellationToken);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return View(model);
        }

        TempData["Success"] = result.Message ?? "Brand created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var result = await _brandService.GetByIdAsync(id, cancellationToken);
        if (!result.Success || result.Data is null)
        {
            TempData["Error"] = result.Message ?? "Brand not found.";
            return RedirectToAction(nameof(Index));
        }

        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        BrandDto model,
        IFormFile? logoFile,
        IFormFile? bannerFile,
        CancellationToken cancellationToken)
    {
        if (id != model.Id)
            return BadRequest();

        if (!await ApplyBrandMediaAsync(model, logoFile, bannerFile, cancellationToken))
            return View(model);

        if (!ModelState.IsValid)
            return View(model);

        var result = await _brandService.UpdateAsync(model, cancellationToken);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return View(model);
        }

        TempData["Success"] = result.Message ?? "Brand updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _brandService.DeleteAsync(id, cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Message ?? (result.Success ? "Brand deleted." : "Delete failed.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> ApplyBrandMediaAsync(
        BrandDto model,
        IFormFile? logoFile,
        IFormFile? bannerFile,
        CancellationToken cancellationToken)
    {
        var logo = await BannerMediaHelper.TryUploadImageOrGifAsync(
            logoFile, _fileStorage, model.LogoUrl, cancellationToken, "catalog");
        if (!logo.Success)
        {
            ModelState.AddModelError(nameof(model.LogoUrl), logo.Error ?? "Logo upload failed.");
            TempData["Error"] = logo.Error;
            return false;
        }
        model.LogoUrl = logo.Url;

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
