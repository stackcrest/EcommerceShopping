using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
public class DashboardController : Controller
{
    private readonly IAdminDashboardService _dashboardService;

    public DashboardController(IAdminDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var stats = await _dashboardService.GetStatsAsync(cancellationToken: cancellationToken);
        var chart = await _dashboardService.GetSalesChartAsync(DateTime.UtcNow.AddDays(-30), DateTime.UtcNow, cancellationToken);
        ViewBag.Chart = chart.Data;
        return View(stats.Data);
    }
}
