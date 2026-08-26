using Asp.Versioning;
using LuxeWear.Api.Extensions;
using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Shopping;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Api.Controllers.v1;

[ApiController]
[ApiVersion("1.0")]
[Authorize(Roles = Roles.Customer)]
[Route("api/v{version:apiVersion}/[controller]")]
public class WishlistController : ControllerBase
{
    private readonly IWishlistService _wishlist;
    private readonly ICurrentUserService _currentUser;

    public WishlistController(IWishlistService wishlist, ICurrentUserService currentUser)
    {
        _wishlist = wishlist;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<WishlistDto>>> Get(CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<WishlistDto>.Fail("Unauthorized."));

        return this.ToActionResult(await _wishlist.GetAsync(_currentUser.UserId, cancellationToken));
    }

    [HttpPost("items")]
    public async Task<ActionResult<ApiResponse<WishlistDto>>> Add(
        [FromBody] AddWishlistItemRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<WishlistDto>.Fail("Unauthorized."));

        return this.ToActionResult(await _wishlist.AddAsync(
            _currentUser.UserId, request.ProductId, request.VariantId, cancellationToken));
    }

    [HttpDelete("items/{wishlistItemId:guid}")]
    public async Task<ActionResult<ApiResponse<WishlistDto>>> Remove(
        Guid wishlistItemId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<WishlistDto>.Fail("Unauthorized."));

        return this.ToActionResult(await _wishlist.RemoveAsync(_currentUser.UserId, wishlistItemId, cancellationToken));
    }

    [HttpPost("items/{wishlistItemId:guid}/move-to-cart")]
    public async Task<ActionResult<ApiResponse<CartDto>>> MoveToCart(
        Guid wishlistItemId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<CartDto>.Fail("Unauthorized."));

        return this.ToActionResult(await _wishlist.MoveToCartAsync(_currentUser.UserId, wishlistItemId, cancellationToken));
    }

    [HttpPost("share")]
    public async Task<ActionResult<ApiResponse<WishlistDto>>> Share(CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<WishlistDto>.Fail("Unauthorized."));

        return this.ToActionResult(await _wishlist.ShareAsync(_currentUser.UserId, cancellationToken));
    }

    [HttpGet("shared/{shareToken}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<WishlistDto>>> GetShared(
        string shareToken,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _wishlist.GetByShareTokenAsync(shareToken, cancellationToken));
}

public class AddWishlistItemRequest
{
    public Guid ProductId { get; set; }
    public Guid? VariantId { get; set; }
}
