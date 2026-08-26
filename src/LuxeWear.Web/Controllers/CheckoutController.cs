using System.Security.Claims;
using LuxeWear.Application.DTOs.Auth;
using LuxeWear.Application.DTOs.Shopping;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using LuxeWear.Infrastructure.Identity;
using LuxeWear.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Controllers;

[Authorize]
public class CheckoutController : Controller
{
    private readonly ICheckoutService _checkoutService;
    private readonly IOrderService _orderService;
    private readonly IUserProfileService _profileService;
    private readonly UserManager<ApplicationUser> _userManager;

    public CheckoutController(
        ICheckoutService checkoutService,
        IOrderService orderService,
        IUserProfileService profileService,
        UserManager<ApplicationUser> userManager)
    {
        _checkoutService = checkoutService;
        _orderService = orderService;
        _profileService = profileService;
        _userManager = userManager;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private string SessionId => CartSessionHelper.GetOrCreateSessionId(HttpContext);
    private bool IsStaff => User.IsInRole(Roles.Admin) || User.IsInRole(Roles.SuperAdmin);

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (IsStaff)
        {
            TempData["Toast"] = "Staff accounts (Admin / SuperAdmin) cannot place storefront orders.";
            return RedirectToAction("Index", "Cart");
        }

        var checkout = await _checkoutService.PrepareCheckoutAsync(UserId, SessionId, cancellationToken);
        if (!checkout.Success || checkout.Data is null)
        {
            TempData["Toast"] = checkout.Message ?? "Your bag is empty.";
            return RedirectToAction("Index", "Cart");
        }

        var model = checkout.Data;
        var user = await _userManager.GetUserAsync(User);
        var profileResult = await _profileService.GetAsync(UserId, cancellationToken);
        var profile = profileResult.Data;
        var addresses = profile?.Addresses ?? new List<AddressDto>();

        var fullName = BuildFullName(profile, user);
        var phone = FirstNonEmpty(profile?.PhoneNumber, user?.PhoneNumber, profile?.WhatsAppNumber, user?.WhatsAppNumber);

        // Prefill contact from logged-in account — do not force re-entry.
        model.ShippingAddress ??= new CheckoutAddressDto();
        if (string.IsNullOrWhiteSpace(model.ShippingAddress.FullName))
            model.ShippingAddress.FullName = fullName;
        if (string.IsNullOrWhiteSpace(model.ShippingAddress.Phone))
            model.ShippingAddress.Phone = phone;

        var preferred = addresses.FirstOrDefault(a => a.IsDefault) ?? addresses.FirstOrDefault();
        if (preferred is not null && string.IsNullOrWhiteSpace(model.ShippingAddress.AddressLine1))
            ApplyAddress(model.ShippingAddress, preferred, fullName, phone);

        if (string.IsNullOrWhiteSpace(model.ShippingAddress.Country))
            model.ShippingAddress.Country = "India";

        ViewBag.Addresses = addresses;
        ViewBag.CustomerName = fullName;
        ViewBag.CustomerPhone = phone;
        ViewBag.CustomerEmail = user?.Email ?? User.Identity?.Name ?? profile?.Email ?? "";
        ViewBag.HasCompleteAddress = IsComplete(model.ShippingAddress);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(PlaceOrderDto dto, CancellationToken cancellationToken)
    {
        if (IsStaff)
        {
            TempData["Toast"] = "Staff accounts (Admin / SuperAdmin) cannot place storefront orders.";
            return RedirectToAction("Index", "Cart");
        }

        // Re-apply account contact if the form somehow omitted them.
        var user = await _userManager.GetUserAsync(User);
        var profile = (await _profileService.GetAsync(UserId, cancellationToken)).Data;
        dto.ShippingAddress ??= new CheckoutAddressDto();
        if (string.IsNullOrWhiteSpace(dto.ShippingAddress.FullName))
            dto.ShippingAddress.FullName = BuildFullName(profile, user);
        if (string.IsNullOrWhiteSpace(dto.ShippingAddress.Phone))
            dto.ShippingAddress.Phone = FirstNonEmpty(profile?.PhoneNumber, user?.PhoneNumber, profile?.WhatsAppNumber, user?.WhatsAppNumber);

        dto.SessionId ??= SessionId;
        var result = await _orderService.CreateFromCartAsync(UserId, dto, cancellationToken);
        if (!result.Success || result.Data is null)
        {
            TempData["Toast"] = result.Message ?? "Unable to place order.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Toast"] = $"Order {result.Data.OrderNumber} confirmed.";
        return RedirectToAction("Details", "Order", new { id = result.Data.Id });
    }

    private static void ApplyAddress(CheckoutAddressDto target, AddressDto source, string fallbackName, string fallbackPhone)
    {
        target.FullName = string.IsNullOrWhiteSpace(source.FullName) ? fallbackName : source.FullName;
        target.Phone = string.IsNullOrWhiteSpace(source.Phone) ? fallbackPhone : source.Phone;
        target.AddressLine1 = source.AddressLine1;
        target.AddressLine2 = source.AddressLine2;
        target.City = source.City;
        target.State = source.State;
        target.PostalCode = source.PostalCode;
        target.Country = string.IsNullOrWhiteSpace(source.Country) ? "India" : source.Country;
        target.Latitude = source.Latitude;
        target.Longitude = source.Longitude;
    }

    private static string BuildFullName(UserProfileDto? profile, ApplicationUser? user)
    {
        var fromProfile = $"{profile?.FirstName} {profile?.LastName}".Trim();
        if (!string.IsNullOrWhiteSpace(fromProfile))
            return fromProfile;
        if (!string.IsNullOrWhiteSpace(profile?.DisplayName))
            return profile.DisplayName!;
        var fromUser = $"{user?.FirstName} {user?.LastName}".Trim();
        if (!string.IsNullOrWhiteSpace(fromUser))
            return fromUser;
        return user?.Email ?? profile?.Email ?? "";
    }

    private static string FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim() ?? "";

    private static bool IsComplete(CheckoutAddressDto a) =>
        !string.IsNullOrWhiteSpace(a.FullName)
        && !string.IsNullOrWhiteSpace(a.Phone)
        && !string.IsNullOrWhiteSpace(a.AddressLine1)
        && !string.IsNullOrWhiteSpace(a.City)
        && !string.IsNullOrWhiteSpace(a.State)
        && !string.IsNullOrWhiteSpace(a.PostalCode)
        && !string.IsNullOrWhiteSpace(a.Country);
}
