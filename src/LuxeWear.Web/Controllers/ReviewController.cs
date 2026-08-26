using System.Security.Claims;
using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Controllers;

[Authorize]
public class ReviewController : Controller
{
    private readonly IReviewService _reviewService;

    public ReviewController(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReviewCreateDto dto, string? returnSlug, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _reviewService.CreateAsync(userId, dto, cancellationToken);
        TempData["Toast"] = result.Success ? "Review submitted for moderation." : result.Message;

        if (!string.IsNullOrWhiteSpace(returnSlug))
            return RedirectToAction("Details", "Shop", new { slug = returnSlug });

        return RedirectToAction("Index", "Shop");
    }
}
