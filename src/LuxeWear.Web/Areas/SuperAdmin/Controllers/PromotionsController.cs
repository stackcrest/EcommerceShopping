using LuxeWear.Application.DTOs.Marketing;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class PromotionsController : Controller
{
    private readonly IPromotionService _promotionService;

    public PromotionsController(IPromotionService promotionService) => _promotionService = promotionService;

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var result = await _promotionService.GetAllAsync(cancellationToken);
        return View(result.Data ?? Array.Empty<PromotionDto>());
    }

    public IActionResult Create() => View(new PromotionDto
    {
        IsActive = true,
        Type = "Featured",
        StartDate = DateTime.UtcNow.Date,
        EndDate = DateTime.UtcNow.Date.AddMonths(1)
    });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PromotionDto model, CancellationToken cancellationToken)
    {
        var result = await _promotionService.CreateAsync(model, cancellationToken);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return View(model);
        }
        TempData["Success"] = "Promotion created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var result = await _promotionService.GetByIdAsync(id, cancellationToken);
        if (!result.Success || result.Data is null)
            return NotFound();
        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PromotionDto model, CancellationToken cancellationToken)
    {
        var result = await _promotionService.UpdateAsync(model, cancellationToken);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return View(model);
        }
        TempData["Success"] = "Promotion updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        var result = await _promotionService.DeactivateAsync(id, cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Promotion deactivated." : result.Message;
        return RedirectToAction(nameof(Index));
    }
}
