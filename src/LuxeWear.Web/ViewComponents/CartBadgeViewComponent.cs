using LuxeWear.Application.Interfaces;
using LuxeWear.Web.Helpers;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.ViewComponents;

public class CartBadgeViewComponent : ViewComponent
{
    private readonly ICartService _cartService;

    public CartBadgeViewComponent(ICartService cartService)
    {
        _cartService = cartService;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = HttpContext.User.Identity?.IsAuthenticated == true
            ? HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            : null;
        var sessionId = CartSessionHelper.GetOrCreateSessionId(HttpContext);
        var cart = await _cartService.GetCartAsync(userId, sessionId);
        return View(cart.Data?.ItemCount ?? 0);
    }
}
