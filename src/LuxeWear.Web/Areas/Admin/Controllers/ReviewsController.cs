using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
public class ReviewsController : Controller
{
    private readonly IReviewService _reviewService;

    public ReviewsController(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    public async Task<IActionResult> Index(string? filter, CancellationToken cancellationToken)
    {
        bool? approved = filter?.ToLowerInvariant() switch
        {
            "pending" => false,
            "approved" => true,
            _ => null
        };

        var result = await _reviewService.GetAllAsync(approved, cancellationToken);
        ViewBag.Filter = filter ?? "all";
        ViewBag.PendingCount = (await _reviewService.GetAllAsync(false, cancellationToken)).Data?.Count ?? 0;
        return View(result.Data ?? Array.Empty<Application.DTOs.Catalog.ProductReviewDto>());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Moderate(Guid reviewId, bool approve, string? adminReply, string? returnFilter, CancellationToken cancellationToken)
    {
        var result = await _reviewService.ModerateAsync(reviewId, approve, adminReply, cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Message ?? (result.Success
            ? (approve ? "Review approved." : "Review rejected.")
            : "Moderation failed.");
        return RedirectToAction(nameof(Index), new { filter = returnFilter });
    }
}
