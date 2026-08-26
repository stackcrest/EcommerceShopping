using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class MaintenanceController : Controller
{
    private readonly ICmsService _cmsService;

    public MaintenanceController(ICmsService cmsService) => _cmsService = cmsService;

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var settings = await _cmsService.GetWebsiteSettingsAsync(cancellationToken);
        var mode = (settings.Data ?? Array.Empty<WebsiteSettingDto>())
            .FirstOrDefault(s => s.Key.Equals("MaintenanceMode", StringComparison.OrdinalIgnoreCase));

        ViewBag.Enabled = string.Equals(mode?.Value, "true", StringComparison.OrdinalIgnoreCase);
        ViewBag.Setting = mode ?? new WebsiteSettingDto
        {
            Key = "MaintenanceMode",
            Value = "false",
            Group = "System",
            Description = "Toggle storefront maintenance mode"
        };
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(bool enabled, Guid? id, CancellationToken cancellationToken)
    {
        var dto = new WebsiteSettingDto
        {
            Id = id ?? Guid.Empty,
            Key = "MaintenanceMode",
            Value = enabled ? "true" : "false",
            Group = "System",
            Description = "Toggle storefront maintenance mode"
        };

        var result = await _cmsService.UpdateWebsiteSettingsAsync(new[] { dto }, cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? (enabled ? "Maintenance mode enabled." : "Maintenance mode disabled.")
            : result.Message;
        return RedirectToAction(nameof(Index));
    }
}
