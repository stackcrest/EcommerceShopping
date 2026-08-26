using Asp.Versioning;
using LuxeWear.Api.Extensions;
using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Orders;
using LuxeWear.Application.DTOs.Shopping;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Api.Controllers.v1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public class CheckoutController : ControllerBase
{
    private readonly ICheckoutService _checkout;
    private readonly IOrderService _orders;
    private readonly ICurrentUserService _currentUser;

    public CheckoutController(
        ICheckoutService checkout,
        IOrderService orders,
        ICurrentUserService currentUser)
    {
        _checkout = checkout;
        _orders = orders;
        _currentUser = currentUser;
    }

    [HttpGet("prepare")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<CheckoutDto>>> Prepare(CancellationToken cancellationToken)
        => this.ToActionResult(await _checkout.PrepareCheckoutAsync(
            _currentUser.UserId, this.GetSessionId(), cancellationToken));

    [HttpPost("calculate")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<CartTotals>>> Calculate(
        [FromBody] CalculateTotalsRequest request,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _checkout.CalculateTotalsAsync(
            request.CartId, request.CouponCode, cancellationToken));

    [HttpPost("validate")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<CheckoutDto>>> ValidateStep(
        [FromBody] ValidateCheckoutRequest request,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _checkout.ValidateStepAsync(
            request.Checkout, request.Step, cancellationToken));

    [HttpPost("place-order")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<OrderDetailDto>>> PlaceOrder(
        [FromBody] PlaceOrderDto dto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<OrderDetailDto>.Fail("Unauthorized."));

        if (_currentUser.IsInRole(Roles.Admin) || _currentUser.IsInRole(Roles.SuperAdmin))
            return BadRequest(ApiResponse<OrderDetailDto>.Fail("Staff accounts (Admin / SuperAdmin) cannot place storefront orders."));

        dto.SessionId ??= this.GetSessionId();
        return this.ToActionResult(await _orders.CreateFromCartAsync(_currentUser.UserId, dto, cancellationToken));
    }
}

public class CalculateTotalsRequest
{
    public Guid CartId { get; set; }
    public string? CouponCode { get; set; }
}

public class ValidateCheckoutRequest
{
    public CheckoutDto Checkout { get; set; } = new();
    public string Step { get; set; } = "shipping";
}
