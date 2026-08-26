using Asp.Versioning;
using LuxeWear.Api.Extensions;
using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Admin;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Api.Controllers.v1;

[ApiController]
[ApiVersion("1.0")]
[Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
[Route("api/v{version:apiVersion}/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly IAdminDashboardService _dashboard;

    public DashboardController(IAdminDashboardService dashboard) => _dashboard = dashboard;

    [HttpGet("stats")]
    public async Task<ActionResult<ApiResponse<DashboardStatsDto>>> Stats(
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        CancellationToken cancellationToken = default)
        => this.ToActionResult(await _dashboard.GetStatsAsync(from, to, cancellationToken));

    [HttpGet("sales-chart")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SalesChartDto>>>> SalesChart(
        [FromQuery] DateTime from,
        [FromQuery] DateTime to,
        CancellationToken cancellationToken = default)
        => this.ToActionResult(await _dashboard.GetSalesChartAsync(from, to, cancellationToken));
}
