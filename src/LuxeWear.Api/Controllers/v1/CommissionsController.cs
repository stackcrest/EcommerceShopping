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
public class CommissionsController : ControllerBase
{
    private readonly ICommissionService _commissions;

    public CommissionsController(ICommissionService commissions) => _commissions = commissions;

    [HttpGet("report")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CommissionReportDto>>>> Report(
        [FromQuery] DateTime from,
        [FromQuery] DateTime to,
        CancellationToken cancellationToken = default)
        => this.ToActionResult(await _commissions.GetReportAsync(from, to, cancellationToken));

    [HttpGet("order/{orderId:guid}")]
    public async Task<ActionResult<ApiResponse<decimal>>> CalculateForOrder(
        Guid orderId,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _commissions.CalculateForOrderAsync(orderId, cancellationToken));
}
