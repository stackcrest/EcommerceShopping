using Asp.Versioning;
using LuxeWear.Api.Extensions;
using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Marketing;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Api.Controllers.v1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public class CouponsController : ControllerBase
{
    private readonly ICouponService _coupons;
    private readonly ICurrentUserService _currentUser;

    public CouponsController(ICouponService coupons, ICurrentUserService currentUser)
    {
        _coupons = coupons;
        _currentUser = currentUser;
    }

    [HttpPost("validate")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<CouponApplicationResultDto>>> Validate(
        [FromBody] ApplyCouponDto dto,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _coupons.ValidateAndApplyAsync(
            dto.Code, _currentUser.UserId, dto.OrderSubTotal ?? 0m, cancellationToken));

    [HttpGet("{code}")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
    public async Task<ActionResult<ApiResponse<CouponDto>>> GetByCode(string code, CancellationToken cancellationToken)
        => this.ToActionResult(await _coupons.GetByCodeAsync(code, cancellationToken));

    [HttpPost]
    [Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
    public async Task<ActionResult<ApiResponse<CouponDto>>> Create(
        [FromBody] CouponDto dto,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _coupons.CreateAsync(dto, cancellationToken));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
    public async Task<ActionResult<ApiResponse<CouponDto>>> Update(
        Guid id,
        [FromBody] CouponDto dto,
        CancellationToken cancellationToken)
    {
        dto.Id = id;
        return this.ToActionResult(await _coupons.UpdateAsync(dto, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
    public async Task<ActionResult<ApiResponse>> Deactivate(Guid id, CancellationToken cancellationToken)
        => this.ToActionResult(await _coupons.DeactivateAsync(id, cancellationToken));
}
