using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Shopping;
using LuxeWear.Application.Interfaces;
using LuxeWear.Application.Mappings;
using LuxeWear.Application.Options;
using LuxeWear.Domain.Constants;
using LuxeWear.Domain.Entities.Catalog;
using LuxeWear.Domain.Entities.Shopping;
using LuxeWear.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LuxeWear.Application.Services;

public class CartService : ICartService
{
    private readonly IRepository<ShoppingCart> _carts;
    private readonly IRepository<CartItem> _cartItems;
    private readonly IRepository<Product> _products;
    private readonly IRepository<ProductVariant> _variants;
    private readonly IRepository<ProductImage> _images;
    private readonly ICouponService _couponService;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly StoreSettings _settings;
    private readonly ILogger<CartService> _logger;

    public CartService(
        IRepository<ShoppingCart> carts,
        IRepository<CartItem> cartItems,
        IRepository<Product> products,
        IRepository<ProductVariant> variants,
        IRepository<ProductImage> images,
        ICouponService couponService,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        IOptions<StoreSettings> settings,
        ILogger<CartService> logger)
    {
        _carts = carts;
        _cartItems = cartItems;
        _products = products;
        _variants = variants;
        _images = images;
        _couponService = couponService;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _settings = settings.Value;
        _logger = logger;
    }

    private bool IsStaff =>
        _currentUser.IsInRole(Roles.Admin) || _currentUser.IsInRole(Roles.SuperAdmin);

    private static readonly string StaffCartBlocked =
        "Staff accounts (Admin / SuperAdmin) cannot add items to the bag.";

    public async Task<Result<CartDto>> GetCartAsync(string? userId, string? sessionId, CancellationToken cancellationToken = default)
    {
        var cart = await GetOrCreateCartAsync(userId, sessionId, cancellationToken);
        return Result<CartDto>.Ok(await MapCartAsync(cart, cancellationToken));
    }

    public async Task<Result<CartDto>> AddItemAsync(string? userId, AddToCartDto dto, CancellationToken cancellationToken = default)
    {
        if (IsStaff)
            return Result<CartDto>.Failure(StaffCartBlocked);

        if (dto.Quantity <= 0)
            return Result<CartDto>.Failure("Quantity must be at least 1.");

        var product = await _products.GetByIdAsync(dto.ProductId, cancellationToken);
        if (product is null || product.IsDeleted || !product.IsActive)
            return Result<CartDto>.Failure("Product not found or unavailable.");

        ProductVariant? variant = null;
        if (dto.ProductVariantId.HasValue)
        {
            variant = await _variants.GetByIdAsync(dto.ProductVariantId.Value, cancellationToken);
            if (variant is null || variant.IsDeleted || !variant.IsActive || variant.ProductId != product.Id)
                return Result<CartDto>.Failure("Product variant not found.");
        }

        var available = variant?.StockQuantity ?? product.StockQuantity;
        if (available < dto.Quantity)
            return Result<CartDto>.Failure($"Insufficient stock. Available: {available}.");

        var cart = await GetOrCreateCartAsync(userId, dto.SessionId, cancellationToken);
        var existing = (await _cartItems.FindAsync(i =>
                i.ShoppingCartId == cart.Id &&
                i.ProductId == dto.ProductId &&
                i.ProductVariantId == dto.ProductVariantId &&
                !i.IsSavedForLater &&
                !i.IsDeleted, cancellationToken))
            .FirstOrDefault();

        var unitPrice = ProductMapper.GetEffectivePrice(product) + (variant?.PriceAdjustment ?? 0m);

        if (existing is not null)
        {
            var newQty = existing.Quantity + dto.Quantity;
            if (available < newQty)
                return Result<CartDto>.Failure($"Insufficient stock. Available: {available}.");

            existing.Quantity = newQty;
            existing.UnitPrice = unitPrice;
            existing.GiftWrap = dto.GiftWrap || existing.GiftWrap;
            existing.UpdatedAt = DateTime.UtcNow;
            _cartItems.Update(existing);
        }
        else
        {
            await _cartItems.AddAsync(new CartItem
            {
                ShoppingCartId = cart.Id,
                ProductId = dto.ProductId,
                ProductVariantId = dto.ProductVariantId,
                Quantity = dto.Quantity,
                UnitPrice = unitPrice,
                GiftWrap = dto.GiftWrap
            }, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        cart = await ReloadCartAsync(cart.Id, cancellationToken) ?? cart;
        return Result<CartDto>.Ok(await MapCartAsync(cart, cancellationToken), "Item added to cart.");
    }

    public async Task<Result<CartDto>> UpdateItemAsync(string? userId, string? sessionId, UpdateCartItemDto dto, CancellationToken cancellationToken = default)
    {
        if (IsStaff)
            return Result<CartDto>.Failure(StaffCartBlocked);

        var cart = await FindCartAsync(userId, sessionId, cancellationToken);
        if (cart is null)
            return Result<CartDto>.Failure("Cart not found.");

        var item = await _cartItems.GetByIdAsync(dto.CartItemId, cancellationToken);
        if (item is null || item.IsDeleted || item.ShoppingCartId != cart.Id)
            return Result<CartDto>.Failure("Cart item not found.");

        if (dto.Quantity <= 0)
        {
            _cartItems.Remove(item);
        }
        else
        {
            var stockCheck = await CheckItemStockAsync(item.ProductId, item.ProductVariantId, dto.Quantity, cancellationToken);
            if (!stockCheck.Success)
                return Result<CartDto>.Failure(stockCheck.Message ?? "Insufficient stock.");

            item.Quantity = dto.Quantity;
            if (dto.GiftWrap.HasValue)
                item.GiftWrap = dto.GiftWrap.Value;
            item.UpdatedAt = DateTime.UtcNow;
            _cartItems.Update(item);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        cart = await ReloadCartAsync(cart.Id, cancellationToken) ?? cart;
        return Result<CartDto>.Ok(await MapCartAsync(cart, cancellationToken), "Cart updated.");
    }

    public async Task<Result<CartDto>> RemoveItemAsync(string? userId, string? sessionId, Guid cartItemId, CancellationToken cancellationToken = default)
    {
        var cart = await FindCartAsync(userId, sessionId, cancellationToken);
        if (cart is null)
            return Result<CartDto>.Failure("Cart not found.");

        var item = await _cartItems.GetByIdAsync(cartItemId, cancellationToken);
        if (item is null || item.ShoppingCartId != cart.Id)
            return Result<CartDto>.Failure("Cart item not found.");

        _cartItems.Remove(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        cart = await ReloadCartAsync(cart.Id, cancellationToken) ?? cart;
        return Result<CartDto>.Ok(await MapCartAsync(cart, cancellationToken), "Item removed.");
    }

    public async Task<Result<CartDto>> ApplyCouponAsync(string? userId, string? sessionId, string couponCode, CancellationToken cancellationToken = default)
    {
        var cart = await FindCartAsync(userId, sessionId, cancellationToken);
        if (cart is null)
            return Result<CartDto>.Failure("Cart not found.");

        var items = await GetActiveItemsAsync(cart.Id, cancellationToken);
        var subTotal = items.Sum(i => i.UnitPrice * i.Quantity);
        var couponResult = await _couponService.ValidateAndApplyAsync(couponCode, userId, subTotal, cancellationToken);
        if (!couponResult.Success || couponResult.Data is null || !couponResult.Data.IsValid)
            return Result<CartDto>.Failure(couponResult.Data?.Message ?? couponResult.Message ?? "Invalid coupon.");

        cart.CouponCode = couponCode.Trim().ToUpperInvariant();
        cart.UpdatedAt = DateTime.UtcNow;
        _carts.Update(cart);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<CartDto>.Ok(await MapCartAsync(cart, cancellationToken), "Coupon applied.");
    }

    public async Task<Result<CartDto>> RemoveCouponAsync(string? userId, string? sessionId, CancellationToken cancellationToken = default)
    {
        var cart = await FindCartAsync(userId, sessionId, cancellationToken);
        if (cart is null)
            return Result<CartDto>.Failure("Cart not found.");

        cart.CouponCode = null;
        cart.UpdatedAt = DateTime.UtcNow;
        _carts.Update(cart);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<CartDto>.Ok(await MapCartAsync(cart, cancellationToken), "Coupon removed.");
    }

    public async Task<Result<CartDto>> SaveForLaterAsync(string? userId, string? sessionId, Guid cartItemId, CancellationToken cancellationToken = default)
    {
        var cart = await FindCartAsync(userId, sessionId, cancellationToken);
        if (cart is null)
            return Result<CartDto>.Failure("Cart not found.");

        var item = await _cartItems.GetByIdAsync(cartItemId, cancellationToken);
        if (item is null || item.ShoppingCartId != cart.Id)
            return Result<CartDto>.Failure("Cart item not found.");

        item.IsSavedForLater = true;
        item.UpdatedAt = DateTime.UtcNow;
        _cartItems.Update(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<CartDto>.Ok(await MapCartAsync(cart, cancellationToken), "Saved for later.");
    }

    public async Task<Result<CartDto>> MoveToCartAsync(string? userId, string? sessionId, Guid cartItemId, CancellationToken cancellationToken = default)
    {
        var cart = await FindCartAsync(userId, sessionId, cancellationToken);
        if (cart is null)
            return Result<CartDto>.Failure("Cart not found.");

        var item = await _cartItems.GetByIdAsync(cartItemId, cancellationToken);
        if (item is null || item.ShoppingCartId != cart.Id)
            return Result<CartDto>.Failure("Cart item not found.");

        var stock = await CheckItemStockAsync(item.ProductId, item.ProductVariantId, item.Quantity, cancellationToken);
        if (!stock.Success)
            return Result<CartDto>.Failure(stock.Message ?? "Insufficient stock.");

        item.IsSavedForLater = false;
        item.UpdatedAt = DateTime.UtcNow;
        _cartItems.Update(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<CartDto>.Ok(await MapCartAsync(cart, cancellationToken), "Moved to cart.");
    }

    public async Task<Result> ClearCartAsync(Guid cartId, CancellationToken cancellationToken = default)
    {
        var items = await _cartItems.FindAsync(i => i.ShoppingCartId == cartId && !i.IsDeleted, cancellationToken);
        foreach (var item in items)
            _cartItems.Remove(item);

        var cart = await _carts.GetByIdAsync(cartId, cancellationToken);
        if (cart is not null)
        {
            cart.CouponCode = null;
            cart.UpdatedAt = DateTime.UtcNow;
            _carts.Update(cart);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok("Cart cleared.");
    }

    private async Task<Result> CheckItemStockAsync(Guid productId, Guid? variantId, int quantity, CancellationToken cancellationToken)
    {
        if (variantId.HasValue)
        {
            var variant = await _variants.GetByIdAsync(variantId.Value, cancellationToken);
            if (variant is null || variant.StockQuantity < quantity)
                return Result.Failure($"Insufficient stock. Available: {variant?.StockQuantity ?? 0}.");
            return Result.Ok();
        }

        var product = await _products.GetByIdAsync(productId, cancellationToken);
        if (product is null || product.StockQuantity < quantity)
            return Result.Failure($"Insufficient stock. Available: {product?.StockQuantity ?? 0}.");
        return Result.Ok();
    }

    private async Task<ShoppingCart> GetOrCreateCartAsync(string? userId, string? sessionId, CancellationToken cancellationToken)
    {
        var existing = await FindCartAsync(userId, sessionId, cancellationToken);
        if (existing is not null)
        {
            if (!string.IsNullOrEmpty(userId) && existing.UserId != userId)
            {
                existing.UserId = userId;
                existing.UpdatedAt = DateTime.UtcNow;
                _carts.Update(existing);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            return existing;
        }

        var cart = new ShoppingCart
        {
            UserId = userId,
            SessionId = sessionId ?? Guid.NewGuid().ToString("N")
        };
        await _carts.AddAsync(cart, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Created cart {CartId} for user {UserId}", cart.Id, userId);
        return cart;
    }

    private async Task<ShoppingCart?> FindCartAsync(string? userId, string? sessionId, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(userId))
        {
            var byUser = (await _carts.FindAsync(c => c.UserId == userId && !c.IsDeleted, cancellationToken))
                .OrderByDescending(c => c.UpdatedAt ?? c.CreatedAt)
                .FirstOrDefault();
            if (byUser is not null)
                return await ReloadCartAsync(byUser.Id, cancellationToken);
        }

        if (!string.IsNullOrEmpty(sessionId))
        {
            var bySession = (await _carts.FindAsync(c => c.SessionId == sessionId && !c.IsDeleted, cancellationToken))
                .OrderByDescending(c => c.UpdatedAt ?? c.CreatedAt)
                .FirstOrDefault();
            if (bySession is not null)
                return await ReloadCartAsync(bySession.Id, cancellationToken);
        }

        return null;
    }

    private async Task<ShoppingCart?> ReloadCartAsync(Guid cartId, CancellationToken cancellationToken)
    {
        var cart = await _carts.GetByIdAsync(cartId, cancellationToken);
        if (cart is null) return null;
        cart.Items = (await _cartItems.FindAsync(i => i.ShoppingCartId == cartId && !i.IsDeleted, cancellationToken)).ToList();
        return cart;
    }

    private async Task<IReadOnlyList<CartItem>> GetActiveItemsAsync(Guid cartId, CancellationToken cancellationToken) =>
        await _cartItems.FindAsync(i => i.ShoppingCartId == cartId && !i.IsDeleted && !i.IsSavedForLater, cancellationToken);

    internal async Task<CartDto> MapCartAsync(ShoppingCart cart, CancellationToken cancellationToken)
    {
        cart.Items ??= (await _cartItems.FindAsync(i => i.ShoppingCartId == cart.Id && !i.IsDeleted, cancellationToken)).ToList();

        var productIds = cart.Items.Select(i => i.ProductId).Distinct().ToList();
        var variantIds = cart.Items.Where(i => i.ProductVariantId.HasValue).Select(i => i.ProductVariantId!.Value).Distinct().ToList();
        var products = (await _products.FindAsync(p => productIds.Contains(p.Id), cancellationToken)).ToDictionary(p => p.Id);
        var variants = (await _variants.FindAsync(v => variantIds.Contains(v.Id), cancellationToken)).ToDictionary(v => v.Id);
        var images = (await _images.FindAsync(i => productIds.Contains(i.ProductId) && !i.IsDeleted, cancellationToken))
            .GroupBy(i => i.ProductId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.DisplayOrder).First());

        foreach (var p in products.Values)
            p.Images = images.TryGetValue(p.Id, out var img) ? new List<ProductImage> { img } : new List<ProductImage>();

        var active = new List<CartItemDto>();
        var saved = new List<CartItemDto>();
        foreach (var item in cart.Items)
        {
            products.TryGetValue(item.ProductId, out var product);
            ProductVariant? variant = null;
            if (item.ProductVariantId.HasValue)
                variants.TryGetValue(item.ProductVariantId.Value, out variant);

            var dto = CartMapper.ToItemDto(item, product, variant);
            if (item.IsSavedForLater) saved.Add(dto);
            else active.Add(dto);
        }

        var subTotal = active.Sum(i => i.LineTotal);
        var discount = 0m;
        if (!string.IsNullOrWhiteSpace(cart.CouponCode))
        {
            var coupon = await _couponService.ValidateAndApplyAsync(cart.CouponCode, cart.UserId, subTotal, cancellationToken);
            if (coupon.Success && coupon.Data is { IsValid: true })
                discount = coupon.Data.DiscountAmount;
            else
                cart.CouponCode = null;
        }

        var giftWrapCount = cart.Items.Count(i => !i.IsSavedForLater && i.GiftWrap);
        var totals = CartTotalsCalculator.Calculate(subTotal, discount, giftWrapCount, _settings);
        return CartMapper.ToDto(cart, totals, active, saved);
    }
}
