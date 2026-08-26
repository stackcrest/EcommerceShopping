using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Shopping;

namespace LuxeWear.Application.Interfaces;

public interface ICartService
{
    Task<Result<CartDto>> GetCartAsync(string? userId, string? sessionId, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> AddItemAsync(string? userId, AddToCartDto dto, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> UpdateItemAsync(string? userId, string? sessionId, UpdateCartItemDto dto, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> RemoveItemAsync(string? userId, string? sessionId, Guid cartItemId, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> ApplyCouponAsync(string? userId, string? sessionId, string couponCode, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> RemoveCouponAsync(string? userId, string? sessionId, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> SaveForLaterAsync(string? userId, string? sessionId, Guid cartItemId, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> MoveToCartAsync(string? userId, string? sessionId, Guid cartItemId, CancellationToken cancellationToken = default);
    Task<Result> ClearCartAsync(Guid cartId, CancellationToken cancellationToken = default);
}

public interface IWishlistService
{
    Task<Result<WishlistDto>> GetAsync(string userId, CancellationToken cancellationToken = default);
    Task<Result<WishlistDto>> AddAsync(string userId, Guid productId, Guid? variantId = null, CancellationToken cancellationToken = default);
    Task<Result<WishlistDto>> RemoveAsync(string userId, Guid wishlistItemId, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> MoveToCartAsync(string userId, Guid wishlistItemId, CancellationToken cancellationToken = default);
    Task<Result<WishlistDto>> ShareAsync(string userId, CancellationToken cancellationToken = default);
    Task<Result<WishlistDto>> GetByShareTokenAsync(string shareToken, CancellationToken cancellationToken = default);
}

public interface ICheckoutService
{
    Task<Result<CheckoutDto>> PrepareCheckoutAsync(string? userId, string? sessionId, CancellationToken cancellationToken = default);
    Task<Result<CheckoutDto>> ValidateStepAsync(CheckoutDto checkout, string step, CancellationToken cancellationToken = default);
    Task<Result<CartTotals>> CalculateTotalsAsync(Guid cartId, string? couponCode = null, CancellationToken cancellationToken = default);
}
