using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class CmsController : Controller
{
    private readonly ICmsService _cmsService;
    private readonly IBannerService _bannerService;

    public CmsController(ICmsService cmsService, IBannerService bannerService)
    {
        _cmsService = cmsService;
        _bannerService = bannerService;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var menus = await _cmsService.GetMenusAsync(activeOnly: false, cancellationToken);
        var banners = await _bannerService.GetAllAsync(cancellationToken);
        var faqs = await _cmsService.GetFaqsAsync(cancellationToken);
        var pages = await _cmsService.GetPagesAsync(cancellationToken);
        ViewBag.Banners = banners.Data;
        ViewBag.Faqs = faqs.Data;
        ViewBag.Pages = pages.Data;
        return View(menus.Data);
    }

    public IActionResult CreateMenu() => View(new MenuDto { IsActive = true, Location = "Header" });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateMenu(MenuDto model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _cmsService.CreateMenuAsync(model, cancellationToken);
        if (!result.Success || result.Data is null)
        {
            TempData["Error"] = result.Message;
            return View(model);
        }

        TempData["Success"] = "Menu created.";
        return RedirectToAction(nameof(EditMenu), new { id = result.Data.Id });
    }

    public async Task<IActionResult> EditMenu(Guid id, CancellationToken cancellationToken)
    {
        var result = await _cmsService.GetMenuByIdAsync(id, cancellationToken);
        if (!result.Success || result.Data is null)
            return NotFound();
        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditMenu(Guid id, MenuDto model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(model);

        var result = await _cmsService.UpdateMenuAsync(model, cancellationToken);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return View(model);
        }

        TempData["Success"] = "Menu updated.";
        return RedirectToAction(nameof(EditMenu), new { id });
    }

    public IActionResult CreatePage() => View(new CmsPageDto { IsPublished = true });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePage(CmsPageDto model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _cmsService.CreatePageAsync(model, cancellationToken);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return View(model);
        }

        TempData["Success"] = "Page created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> EditPage(Guid id, CancellationToken cancellationToken)
    {
        var result = await _cmsService.GetPageByIdAsync(id, cancellationToken);
        if (!result.Success || result.Data is null)
            return NotFound();
        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPage(CmsPageDto model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _cmsService.UpdatePageAsync(model, cancellationToken);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return View(model);
        }

        TempData["Success"] = "Page updated.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult CreateFaq() => View(new FaqDto { IsActive = true });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateFaq(FaqDto model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _cmsService.CreateFaqAsync(model, cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "FAQ created." : result.Message;
        return RedirectToAction(nameof(Index));
    }
}
