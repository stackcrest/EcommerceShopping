using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class ThemesController : Controller
{
    private readonly ICmsService _cmsService;

    public ThemesController(ICmsService cmsService)
    {
        _cmsService = cmsService;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var themes = await _cmsService.GetThemeSettingsAsync(cancellationToken);
        return View(themes.Data ?? Array.Empty<ThemeSettingDto>());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(List<ThemeSettingDto> settings, CancellationToken cancellationToken)
    {
        var result = await _cmsService.UpdateThemeSettingsAsync(settings ?? new List<ThemeSettingDto>(), cancellationToken);
        TempData["Toast"] = result.Success ? "Theme colors saved." : result.Message;
        return RedirectToAction(nameof(Index));
    }
}
