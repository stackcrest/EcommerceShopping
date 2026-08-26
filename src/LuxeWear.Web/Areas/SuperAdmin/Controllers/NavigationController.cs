using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class NavigationController : Controller
{
    private readonly ICmsService _cmsService;

    public NavigationController(ICmsService cmsService) => _cmsService = cmsService;

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var menus = await _cmsService.GetMenusAsync(activeOnly: false, cancellationToken);
        return View(menus.Data ?? Array.Empty<MenuDto>());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateItems(List<MenuItemDto> items, CancellationToken cancellationToken)
    {
        var result = await _cmsService.UpdateMenuItemsAsync(items ?? new List<MenuItemDto>(), cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Navigation updated." : result.Message;
        return RedirectToAction(nameof(Index));
    }
}
