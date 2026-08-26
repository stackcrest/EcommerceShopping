using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using LuxeWear.Domain.Enums;
using LuxeWear.Web.Authorization;
using LuxeWear.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
[Authorize(Policy = MenuAccessPolicies.Prefix + AdminMenuSections.SaBanners)]
public class BannersController : Controller
{
    private readonly IBannerService _bannerService;
    private readonly IFileStorageService _fileStorage;

    public BannersController(IBannerService bannerService, IFileStorageService fileStorage)
    {
        _bannerService = bannerService;
        _fileStorage = fileStorage;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var result = await _bannerService.GetAllAsync(cancellationToken);
        return View(result.Data ?? Array.Empty<BannerDto>());
    }

    public IActionResult Create() => View(new BannerDto { IsActive = true, Type = BannerType.Hero });

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(45 * 1024 * 1024)]
    public async Task<IActionResult> Create(
        BannerDto model,
        IFormFile? imageFile,
        IFormFile? mobileImageFile,
        IFormFile? videoFile,
        CancellationToken cancellationToken)
    {
        if (!await ApplyUploadsAsync(model, imageFile, mobileImageFile, videoFile, cancellationToken))
            return View(model);

        if (!HasAnyMedia(model))
        {
            TempData["Error"] = "Add at least one image, GIF, or video (upload or paste a link).";
            return View(model);
        }

        var result = await _bannerService.CreateAsync(model, cancellationToken);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return View(model);
        }
        TempData["Success"] = "Banner created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var result = await _bannerService.GetByIdAsync(id, cancellationToken);
        if (!result.Success || result.Data is null)
            return NotFound();
        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(45 * 1024 * 1024)]
    public async Task<IActionResult> Edit(
        BannerDto model,
        IFormFile? imageFile,
        IFormFile? mobileImageFile,
        IFormFile? videoFile,
        CancellationToken cancellationToken)
    {
        if (!await ApplyUploadsAsync(model, imageFile, mobileImageFile, videoFile, cancellationToken))
            return View(model);

        if (!HasAnyMedia(model))
        {
            TempData["Error"] = "Add at least one image, GIF, or video (upload or paste a link).";
            return View(model);
        }

        var result = await _bannerService.UpdateAsync(model, cancellationToken);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return View(model);
        }
        TempData["Success"] = "Banner updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _bannerService.DeleteAsync(id, cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Banner deleted." : result.Message;
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> ApplyUploadsAsync(
        BannerDto model,
        IFormFile? imageFile,
        IFormFile? mobileImageFile,
        IFormFile? videoFile,
        CancellationToken cancellationToken)
    {
        model.ImageUrl = model.ImageUrl?.Trim() ?? string.Empty;
        model.MobileImageUrl = string.IsNullOrWhiteSpace(model.MobileImageUrl) ? null : model.MobileImageUrl.Trim();
        model.VideoUrl = string.IsNullOrWhiteSpace(model.VideoUrl) ? null : model.VideoUrl.Trim();

        var image = await BannerMediaHelper.TryUploadImageOrGifAsync(imageFile, _fileStorage, model.ImageUrl, cancellationToken);
        if (!image.Success)
        {
            TempData["Error"] = image.Error;
            return false;
        }
        if (!string.IsNullOrWhiteSpace(image.Url))
            model.ImageUrl = image.Url;

        var mobile = await BannerMediaHelper.TryUploadImageOrGifAsync(mobileImageFile, _fileStorage, model.MobileImageUrl, cancellationToken);
        if (!mobile.Success)
        {
            TempData["Error"] = mobile.Error;
            return false;
        }
        if (!string.IsNullOrWhiteSpace(mobile.Url))
            model.MobileImageUrl = mobile.Url;

        var video = await BannerMediaHelper.TryUploadVideoAsync(videoFile, _fileStorage, model.VideoUrl, cancellationToken);
        if (!video.Success)
        {
            TempData["Error"] = video.Error;
            return false;
        }
        if (!string.IsNullOrWhiteSpace(video.Url))
            model.VideoUrl = video.Url;

        return true;
    }

    private static bool HasAnyMedia(BannerDto model) =>
        !string.IsNullOrWhiteSpace(model.ImageUrl)
        || !string.IsNullOrWhiteSpace(model.MobileImageUrl)
        || !string.IsNullOrWhiteSpace(model.VideoUrl);
}
