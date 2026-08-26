using System.Security.Claims;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Controllers;

[Authorize]
public class WishlistController : Controller
{
    private readonly IWishlistService _wishlistService;

    public WishlistController(IWishlistService wishlistService)
    {
        _wishlistService = wishlistService;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var result = await _wishlistService.GetAsync(UserId, cancellationToken);
        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(Guid productId, Guid? variantId, CancellationToken cancellationToken)
    {
        var result = await _wishlistService.AddAsync(UserId, productId, variantId, cancellationToken);
        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return Json(new { success = result.Success, message = result.Message ?? "Saved to wishlist.", count = result.Data?.Items.Count ?? 0 });

        TempData["Toast"] = result.Success ? "Saved to wishlist." : result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(Guid wishlistItemId, CancellationToken cancellationToken)
    {
        var result = await _wishlistService.RemoveAsync(UserId, wishlistItemId, cancellationToken);
        TempData["Toast"] = result.Success ? "Removed." : result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveToCart(Guid wishlistItemId, CancellationToken cancellationToken)
    {
        var result = await _wishlistService.MoveToCartAsync(UserId, wishlistItemId, cancellationToken);
        TempData["Toast"] = result.Success ? "Moved to bag." : result.Message;
        return RedirectToAction("Index", "Cart");
    }
}
