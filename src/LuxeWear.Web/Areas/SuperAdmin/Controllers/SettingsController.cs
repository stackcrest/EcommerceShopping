using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class SettingsController : Controller
{
    private readonly ICmsService _cmsService;

    public SettingsController(ICmsService cmsService)
    {
        _cmsService = cmsService;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var settings = await _cmsService.GetWebsiteSettingsAsync(cancellationToken);
        return View(settings.Data ?? Array.Empty<WebsiteSettingDto>());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(List<WebsiteSettingDto> settings, CancellationToken cancellationToken)
    {
        var result = await _cmsService.UpdateWebsiteSettingsAsync(settings ?? new List<WebsiteSettingDto>(), cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Settings saved." : result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string key, string group, string? value, string? description, CancellationToken cancellationToken)
    {
        var result = await _cmsService.CreateWebsiteSettingAsync(new WebsiteSettingDto
        {
            Key = key?.Trim() ?? string.Empty,
            Group = string.IsNullOrWhiteSpace(group) ? "General" : group.Trim(),
            Value = value ?? string.Empty,
            Description = description
        }, cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Setting created." : result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _cmsService.DeleteWebsiteSettingAsync(id, cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Setting deleted." : result.Message;
        return RedirectToAction(nameof(Index));
    }
}
