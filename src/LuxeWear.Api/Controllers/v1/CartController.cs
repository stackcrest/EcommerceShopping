using Asp.Versioning;
using LuxeWear.Api.Extensions;
using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Shopping;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Api.Controllers.v1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public class CartController : ControllerBase
{
    private readonly ICartService _cart;
    private readonly ICurrentUserService _currentUser;

    public CartController(ICartService cart, ICurrentUserService currentUser)
    {
        _cart = cart;
        _currentUser = currentUser;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<CartDto>>> Get(CancellationToken cancellationToken)
        => this.ToActionResult(await _cart.GetCartAsync(_currentUser.UserId, this.GetSessionId(), cancellationToken));

    [HttpPost("items")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<CartDto>>> AddItem(
        [FromBody] AddToCartDto dto,
        CancellationToken cancellationToken)
    {
        dto.SessionId ??= this.GetSessionId();
        return this.ToActionResult(await _cart.AddItemAsync(_currentUser.UserId, dto, cancellationToken));
    }

    [HttpPut("items")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<CartDto>>> UpdateItem(
        [FromBody] UpdateCartItemDto dto,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _cart.UpdateItemAsync(_currentUser.UserId, this.GetSessionId(), dto, cancellationToken));

    [HttpDelete("items/{cartItemId:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<CartDto>>> RemoveItem(
        Guid cartItemId,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _cart.RemoveItemAsync(_currentUser.UserId, this.GetSessionId(), cartItemId, cancellationToken));

    [HttpPost("coupon")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<CartDto>>> ApplyCoupon(
        [FromBody] ApplyCouponRequest request,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _cart.ApplyCouponAsync(_currentUser.UserId, this.GetSessionId(), request.Code, cancellationToken));

    [HttpDelete("coupon")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<CartDto>>> RemoveCoupon(CancellationToken cancellationToken)
        => this.ToActionResult(await _cart.RemoveCouponAsync(_currentUser.UserId, this.GetSessionId(), cancellationToken));
}

public class ApplyCouponRequest
{
    public string Code { get; set; } = string.Empty;
}
