using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class ShippingController : Controller
{
    private readonly ICmsService _cmsService;

    public ShippingController(ICmsService cmsService) => _cmsService = cmsService;

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var settings = await _cmsService.GetWebsiteSettingsAsync(cancellationToken);
        var shipping = (settings.Data ?? Array.Empty<WebsiteSettingDto>())
            .Where(s => string.Equals(s.Group, "Shipping", StringComparison.OrdinalIgnoreCase)
                        || s.Key.Contains("Shipping", StringComparison.OrdinalIgnoreCase)
                        || s.Key.Contains("FreeShipping", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (shipping.Count == 0)
        {
            shipping =
            [
                new WebsiteSettingDto { Key = "ShippingFee", Value = "99", Group = "Shipping", Description = "Default shipping fee" },
                new WebsiteSettingDto { Key = "FreeShippingThreshold", Value = "999", Group = "Shipping" },
                new WebsiteSettingDto { Key = "ShippingProvider", Value = "Standard Courier", Group = "Shipping" }
            ];
        }

        return View(shipping);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(List<WebsiteSettingDto> settings, CancellationToken cancellationToken)
    {
        foreach (var s in settings ?? new List<WebsiteSettingDto>())
            s.Group ??= "Shipping";

        var result = await _cmsService.UpdateWebsiteSettingsAsync(settings ?? new List<WebsiteSettingDto>(), cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Shipping settings saved." : result.Message;
        return RedirectToAction(nameof(Index));
    }
}
