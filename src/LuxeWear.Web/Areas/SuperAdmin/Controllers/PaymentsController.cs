using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class PaymentsController : Controller
{
    private readonly ICmsService _cmsService;

    public PaymentsController(ICmsService cmsService) => _cmsService = cmsService;

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var settings = await _cmsService.GetWebsiteSettingsAsync(cancellationToken);
        var payment = (settings.Data ?? Array.Empty<WebsiteSettingDto>())
            .Where(s => string.Equals(s.Group, "Payment", StringComparison.OrdinalIgnoreCase)
                        || s.Key.Contains("Cod", StringComparison.OrdinalIgnoreCase)
                        || s.Key.Contains("Razorpay", StringComparison.OrdinalIgnoreCase)
                        || s.Key.Contains("Stripe", StringComparison.OrdinalIgnoreCase)
                        || s.Key.Contains("Payment", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (payment.Count == 0)
        {
            payment =
            [
                new WebsiteSettingDto { Key = "CodEnabled", Value = "true", Group = "Payment", Description = "Cash on delivery" },
                new WebsiteSettingDto { Key = "RazorpayEnabled", Value = "false", Group = "Payment" },
                new WebsiteSettingDto { Key = "StripeEnabled", Value = "false", Group = "Payment" }
            ];
        }

        return View(payment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(List<WebsiteSettingDto> settings, CancellationToken cancellationToken)
    {
        foreach (var s in settings ?? new List<WebsiteSettingDto>())
            s.Group ??= "Payment";

        var result = await _cmsService.UpdateWebsiteSettingsAsync(settings ?? new List<WebsiteSettingDto>(), cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Payment settings saved." : result.Message;
        return RedirectToAction(nameof(Index));
    }
}
