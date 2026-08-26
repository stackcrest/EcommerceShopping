using System.Security.Claims;
using LuxeWear.Application.DTOs.Shopping;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using LuxeWear.Web.Helpers;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Controllers;

public class CartController : Controller
{
    private readonly ICartService _cartService;

    public CartController(ICartService cartService)
    {
        _cartService = cartService;
    }

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private string SessionId => CartSessionHelper.GetOrCreateSessionId(HttpContext);
    private bool IsStaff => User.IsInRole(Roles.Admin) || User.IsInRole(Roles.SuperAdmin);

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var cart = await _cartService.GetCartAsync(UserId, SessionId, cancellationToken);
        ViewBag.IsStaff = IsStaff;
        return View(cart.Data ?? new CartDto());
    }

    [HttpGet]
    public async Task<IActionResult> Summary(CancellationToken cancellationToken)
    {
        var cart = await _cartService.GetCartAsync(UserId, SessionId, cancellationToken);
        return Json(ToCartPayload(cart.Success, cart.Message, cart.Data, canShop: !IsStaff));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(AddToCartDto dto, CancellationToken cancellationToken)
    {
        if (IsStaff)
            return CartJson(false, "Staff accounts (Admin / SuperAdmin) cannot add items to the bag.", null);

        dto.SessionId ??= SessionId;
        var result = await _cartService.AddItemAsync(UserId, dto, cancellationToken);

        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return CartJson(result.Success, result.Message ?? (result.Success ? "Added to bag." : "Unable to add item."), result.Data);

        TempData["Toast"] = result.Success ? "Added to bag." : result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(UpdateCartItemDto dto, CancellationToken cancellationToken)
    {
        if (IsStaff)
            return CartJson(false, "Staff accounts (Admin / SuperAdmin) cannot update the bag.", null);

        var result = await _cartService.UpdateItemAsync(UserId, SessionId, dto, cancellationToken);
        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return CartJson(result.Success, result.Message ?? "Bag updated.", result.Data);

        TempData["Toast"] = result.Success ? "Bag updated." : result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(Guid cartItemId, CancellationToken cancellationToken)
    {
        if (IsStaff)
            return CartJson(false, "Staff accounts (Admin / SuperAdmin) cannot update the bag.", null);

        var result = await _cartService.RemoveItemAsync(UserId, SessionId, cartItemId, cancellationToken);
        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return CartJson(result.Success, result.Message ?? "Item removed.", result.Data);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyCoupon(string couponCode, CancellationToken cancellationToken)
    {
        var result = await _cartService.ApplyCouponAsync(UserId, SessionId, couponCode, cancellationToken);
        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return CartJson(result.Success, result.Message ?? (result.Success ? "Coupon applied." : "Invalid coupon."), result.Data);

        TempData["Toast"] = result.Message ?? (result.Success ? "Coupon applied." : "Invalid coupon.");
        return RedirectToAction(nameof(Index));
    }

    private IActionResult CartJson(bool success, string? message, CartDto? cart) =>
        Json(ToCartPayload(success, message, cart, canShop: !IsStaff));

    private static object ToCartPayload(bool success, string? message, CartDto? cart, bool canShop) => new
    {
        success,
        message,
        canShop,
        itemCount = cart?.ItemCount ?? 0,
        total = cart?.Total ?? 0,
        subTotal = cart?.SubTotal ?? 0,
        discount = cart?.Discount ?? 0,
        tax = cart?.Tax ?? 0,
        shipping = cart?.Shipping ?? 0,
        items = (cart?.Items ?? new List<CartItemDto>()).Select(i => new
        {
            id = i.Id,
            productId = i.ProductId,
            productVariantId = i.ProductVariantId,
            quantity = i.Quantity,
            unitPrice = i.UnitPrice,
            lineTotal = i.LineTotal,
            productName = i.ProductName
        })
    };
}
