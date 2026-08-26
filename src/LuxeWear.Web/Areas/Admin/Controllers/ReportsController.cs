using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
public class ReportsController : Controller
{
    private readonly IAdminDashboardService _dashboardService;

    public ReportsController(IAdminDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    public async Task<IActionResult> Index(DateTime? from, DateTime? to, CancellationToken cancellationToken)
    {
        var rangeTo = to?.ToUniversalTime() ?? DateTime.UtcNow;
        var rangeFrom = from?.ToUniversalTime() ?? rangeTo.AddDays(-30);

        var stats = await _dashboardService.GetStatsAsync(rangeFrom, rangeTo, cancellationToken);
        var chart = await _dashboardService.GetSalesChartAsync(rangeFrom, rangeTo, cancellationToken);

        ViewBag.Chart = chart.Data;
        ViewBag.From = rangeFrom.ToLocalTime().Date;
        ViewBag.To = rangeTo.ToLocalTime().Date;
        return View(stats.Data);
    }
}
