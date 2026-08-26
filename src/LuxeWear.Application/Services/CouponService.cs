using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Marketing;
using LuxeWear.Application.DTOs.Shopping;
using LuxeWear.Application.Interfaces;
using LuxeWear.Application.Mappings;
using LuxeWear.Domain.Entities.Catalog;
using LuxeWear.Domain.Entities.Marketing;
using LuxeWear.Domain.Entities.Shopping;
using LuxeWear.Domain.Enums;
using LuxeWear.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace LuxeWear.Application.Services;

public class CouponService : ICouponService
{
    private readonly IRepository<Coupon> _coupons;
    private readonly IRepository<CouponUsage> _usages;
    private readonly IUnitOfWork _unitOfWork;

    public CouponService(IRepository<Coupon> coupons, IRepository<CouponUsage> usages, IUnitOfWork unitOfWork)
    {
        _coupons = coupons;
        _usages = usages;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<IReadOnlyList<CouponDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = (await _coupons.FindAsync(c => !c.IsDeleted, cancellationToken))
            .OrderByDescending(c => c.CreatedAt)
            .Select(ToDto)
            .ToList();
        return Result<IReadOnlyList<CouponDto>>.Ok(items);
    }

    public async Task<Result<CouponDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var coupon = await _coupons.GetByIdAsync(id, cancellationToken);
        if (coupon is null || coupon.IsDeleted)
            return Result<CouponDto>.Failure("Coupon not found.");
        return Result<CouponDto>.Ok(ToDto(coupon));
    }

    public async Task<Result<CouponApplicationResultDto>> ValidateAndApplyAsync(string code, string? userId, decimal subTotal, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
            return Result<CouponApplicationResultDto>.Failure("Coupon code is required.");

        var normalized = code.Trim().ToUpperInvariant();
        var coupon = (await _coupons.FindAsync(c => c.Code == normalized && !c.IsDeleted, cancellationToken)).FirstOrDefault();
        if (coupon is null)
            return Result<CouponApplicationResultDto>.Ok(new CouponApplicationResultDto
            {
                IsValid = false,
                Code = normalized,
                Message = "Coupon not found."
            });

        var now = DateTime.UtcNow;
        if (!coupon.IsActive || now < coupon.StartDate || now > coupon.EndDate)
            return Result<CouponApplicationResultDto>.Ok(Invalid(normalized, "Coupon is not active or has expired."));

        if (coupon.UsageLimit.HasValue && coupon.UsageCount >= coupon.UsageLimit.Value)
            return Result<CouponApplicationResultDto>.Ok(Invalid(normalized, "Coupon usage limit reached."));

        if (subTotal < coupon.MinimumOrderAmount)
            return Result<CouponApplicationResultDto>.Ok(Invalid(normalized, $"Minimum order amount is {coupon.MinimumOrderAmount:0.00}."));

        if (!string.IsNullOrEmpty(userId) && coupon.PerUserLimit > 0)
        {
            var userUsage = await _usages.CountAsync(u => u.CouponId == coupon.Id && u.UserId == userId && !u.IsDeleted, cancellationToken);
            if (userUsage >= coupon.PerUserLimit)
                return Result<CouponApplicationResultDto>.Ok(Invalid(normalized, "You have already used this coupon the maximum number of times."));
        }

        var discount = coupon.Type switch
        {
            CouponType.Percentage => Math.Round(subTotal * (coupon.Value / 100m), 2, MidpointRounding.AwayFromZero),
            CouponType.FixedAmount => Math.Min(coupon.Value, subTotal),
            CouponType.FreeShipping => 0m,
            CouponType.BuyOneGetOne => Math.Round(subTotal * 0.5m, 2, MidpointRounding.AwayFromZero),
            _ => 0m
        };

        if (coupon.MaximumDiscount.HasValue)
            discount = Math.Min(discount, coupon.MaximumDiscount.Value);

        return Result<CouponApplicationResultDto>.Ok(new CouponApplicationResultDto
        {
            IsValid = true,
            Code = normalized,
            DiscountAmount = discount,
            Type = coupon.Type,
            Message = "Coupon applied successfully."
        });
    }

    public async Task<Result<CouponDto>> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalized = code.Trim().ToUpperInvariant();
        var coupon = (await _coupons.FindAsync(c => c.Code == normalized && !c.IsDeleted, cancellationToken)).FirstOrDefault();
        if (coupon is null)
            return Result<CouponDto>.Failure("Coupon not found.");
        return Result<CouponDto>.Ok(ToDto(coupon));
    }

    public async Task<Result<CouponDto>> CreateAsync(CouponDto dto, CancellationToken cancellationToken = default)
    {
        var code = dto.Code.Trim().ToUpperInvariant();
        if (await _coupons.ExistsAsync(c => c.Code == code && !c.IsDeleted, cancellationToken))
            return Result<CouponDto>.Failure("Coupon code already exists.");

        var entity = new Coupon
        {
            Code = code,
            Description = dto.Description,
            Type = dto.Type,
            Value = dto.Value,
            MinimumOrderAmount = dto.MinimumOrderAmount,
            MaximumDiscount = dto.MaximumDiscount,
            UsageLimit = dto.UsageLimit,
            PerUserLimit = dto.PerUserLimit,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            IsActive = dto.IsActive
        };

        await _coupons.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<CouponDto>.Ok(ToDto(entity), "Coupon created.");
    }

    public async Task<Result<CouponDto>> UpdateAsync(CouponDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _coupons.GetByIdAsync(dto.Id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result<CouponDto>.Failure("Coupon not found.");

        entity.Description = dto.Description;
        entity.Type = dto.Type;
        entity.Value = dto.Value;
        entity.MinimumOrderAmount = dto.MinimumOrderAmount;
        entity.MaximumDiscount = dto.MaximumDiscount;
        entity.UsageLimit = dto.UsageLimit;
        entity.PerUserLimit = dto.PerUserLimit;
        entity.StartDate = dto.StartDate;
        entity.EndDate = dto.EndDate;
        entity.IsActive = dto.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;

        _coupons.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<CouponDto>.Ok(ToDto(entity), "Coupon updated.");
    }

    public async Task<Result> DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _coupons.GetByIdAsync(id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result.Failure("Coupon not found.");

        entity.IsActive = false;
        entity.UpdatedAt = DateTime.UtcNow;
        _coupons.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok("Coupon deactivated.");
    }

    private static CouponApplicationResultDto Invalid(string code, string message) =>
        new() { IsValid = false, Code = code, Message = message };

    private static CouponDto ToDto(Coupon c) =>
        new()
        {
            Id = c.Id,
            Code = c.Code,
            Description = c.Description,
            Type = c.Type,
            Value = c.Value,
            MinimumOrderAmount = c.MinimumOrderAmount,
            MaximumDiscount = c.MaximumDiscount,
            UsageLimit = c.UsageLimit,
            UsageCount = c.UsageCount,
            PerUserLimit = c.PerUserLimit,
            StartDate = c.StartDate,
            EndDate = c.EndDate,
            IsActive = c.IsActive
        };
}

public class WishlistService : IWishlistService
{
    private readonly IRepository<Wishlist> _wishlists;
    private readonly IRepository<WishlistItem> _items;
    private readonly IRepository<Product> _products;
    private readonly IRepository<ProductImage> _images;
    private readonly ICartService _cartService;
    private readonly IUnitOfWork _unitOfWork;

    public WishlistService(
        IRepository<Wishlist> wishlists,
        IRepository<WishlistItem> items,
        IRepository<Product> products,
        IRepository<ProductImage> images,
        ICartService cartService,
        IUnitOfWork unitOfWork)
    {
        _wishlists = wishlists;
        _items = items;
        _products = products;
        _images = images;
        _cartService = cartService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<WishlistDto>> GetAsync(string userId, CancellationToken cancellationToken = default)
    {
        var wishlist = await GetOrCreateAsync(userId, cancellationToken);
        return Result<WishlistDto>.Ok(await MapAsync(wishlist, cancellationToken));
    }

    public async Task<Result<WishlistDto>> AddAsync(string userId, Guid productId, Guid? variantId = null, CancellationToken cancellationToken = default)
    {
        if (!await _products.ExistsAsync(p => p.Id == productId && p.IsActive && !p.IsDeleted, cancellationToken))
            return Result<WishlistDto>.Failure("Product not found.");

        var wishlist = await GetOrCreateAsync(userId, cancellationToken);
        var exists = await _items.ExistsAsync(i =>
            i.WishlistId == wishlist.Id && i.ProductId == productId && i.ProductVariantId == variantId && !i.IsDeleted,
            cancellationToken);

        if (!exists)
        {
            await _items.AddAsync(new WishlistItem
            {
                WishlistId = wishlist.Id,
                ProductId = productId,
                ProductVariantId = variantId,
                AddedAt = DateTime.UtcNow
            }, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        wishlist = await ReloadAsync(wishlist.Id, cancellationToken) ?? wishlist;
        return Result<WishlistDto>.Ok(await MapAsync(wishlist, cancellationToken), "Added to wishlist.");
    }

    public async Task<Result<WishlistDto>> RemoveAsync(string userId, Guid wishlistItemId, CancellationToken cancellationToken = default)
    {
        var wishlist = await GetOrCreateAsync(userId, cancellationToken);
        var item = await _items.GetByIdAsync(wishlistItemId, cancellationToken);
        if (item is null || item.WishlistId != wishlist.Id)
            return Result<WishlistDto>.Failure("Wishlist item not found.");

        _items.Remove(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        wishlist = await ReloadAsync(wishlist.Id, cancellationToken) ?? wishlist;
        return Result<WishlistDto>.Ok(await MapAsync(wishlist, cancellationToken), "Removed from wishlist.");
    }

    public async Task<Result<CartDto>> MoveToCartAsync(string userId, Guid wishlistItemId, CancellationToken cancellationToken = default)
    {
        var wishlist = await GetOrCreateAsync(userId, cancellationToken);
        var item = await _items.GetByIdAsync(wishlistItemId, cancellationToken);
        if (item is null || item.WishlistId != wishlist.Id)
            return Result<CartDto>.Failure("Wishlist item not found.");

        var addResult = await _cartService.AddItemAsync(userId, new AddToCartDto
        {
            ProductId = item.ProductId,
            ProductVariantId = item.ProductVariantId,
            Quantity = 1
        }, cancellationToken);

        if (!addResult.Success)
            return addResult;

        _items.Remove(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<CartDto>.Ok(addResult.Data!, "Moved to cart.");
    }

    public async Task<Result<WishlistDto>> ShareAsync(string userId, CancellationToken cancellationToken = default)
    {
        var wishlist = await GetOrCreateAsync(userId, cancellationToken);
        if (string.IsNullOrEmpty(wishlist.ShareToken))
        {
            wishlist.ShareToken = Guid.NewGuid().ToString("N");
            wishlist.UpdatedAt = DateTime.UtcNow;
            _wishlists.Update(wishlist);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var dto = await MapAsync(wishlist, cancellationToken);
        dto.ShareUrl = $"/wishlist/shared/{wishlist.ShareToken}";
        return Result<WishlistDto>.Ok(dto, "Wishlist share link ready.");
    }

    public async Task<Result<WishlistDto>> GetByShareTokenAsync(string shareToken, CancellationToken cancellationToken = default)
    {
        var wishlist = (await _wishlists.FindAsync(w => w.ShareToken == shareToken && !w.IsDeleted, cancellationToken)).FirstOrDefault();
        if (wishlist is null)
            return Result<WishlistDto>.Failure("Shared wishlist not found.");

        wishlist = await ReloadAsync(wishlist.Id, cancellationToken) ?? wishlist;
        return Result<WishlistDto>.Ok(await MapAsync(wishlist, cancellationToken));
    }

    private async Task<Wishlist> GetOrCreateAsync(string userId, CancellationToken cancellationToken)
    {
        var existing = (await _wishlists.FindAsync(w => w.UserId == userId && !w.IsDeleted, cancellationToken)).FirstOrDefault();
        if (existing is not null)
            return await ReloadAsync(existing.Id, cancellationToken) ?? existing;

        var wishlist = new Wishlist { UserId = userId, Name = "My Wishlist" };
        await _wishlists.AddAsync(wishlist, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return wishlist;
    }

    private async Task<Wishlist?> ReloadAsync(Guid id, CancellationToken cancellationToken)
    {
        var wishlist = await _wishlists.GetByIdAsync(id, cancellationToken);
        if (wishlist is null) return null;
        wishlist.Items = (await _items.FindAsync(i => i.WishlistId == id && !i.IsDeleted, cancellationToken)).ToList();
        return wishlist;
    }

    private async Task<WishlistDto> MapAsync(Wishlist wishlist, CancellationToken cancellationToken)
    {
        wishlist.Items ??= (await _items.FindAsync(i => i.WishlistId == wishlist.Id && !i.IsDeleted, cancellationToken)).ToList();
        var productIds = wishlist.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = (await _products.FindAsync(p => productIds.Contains(p.Id), cancellationToken)).ToDictionary(p => p.Id);
        var images = (await _images.FindAsync(i => productIds.Contains(i.ProductId) && !i.IsDeleted, cancellationToken))
            .GroupBy(i => i.ProductId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.DisplayOrder).First().ImageUrl);

        return new WishlistDto
        {
            Id = wishlist.Id,
            UserId = wishlist.UserId,
            Name = wishlist.Name,
            ShareToken = wishlist.ShareToken,
            ShareUrl = wishlist.ShareToken is null ? null : $"/wishlist/shared/{wishlist.ShareToken}",
            Items = wishlist.Items.Select(i =>
            {
                products.TryGetValue(i.ProductId, out var product);
                return new WishlistItemDto
                {
                    Id = i.Id,
                    ProductId = i.ProductId,
                    ProductVariantId = i.ProductVariantId,
                    ProductName = product?.Name ?? "Product",
                    Slug = product?.Slug ?? string.Empty,
                    BasePrice = product?.BasePrice ?? 0,
                    SalePrice = product?.SalePrice,
                    ImageUrl = images.GetValueOrDefault(i.ProductId),
                    AddedAt = i.AddedAt
                };
            }).ToList()
        };
    }
}

public class PromotionService : IPromotionService
{
    private readonly IRepository<Promotion> _promotions;
    private readonly IUnitOfWork _unitOfWork;

    public PromotionService(IRepository<Promotion> promotions, IUnitOfWork unitOfWork)
    {
        _promotions = promotions;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<IReadOnlyList<PromotionDto>>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var items = (await _promotions.FindAsync(p =>
                p.IsActive && !p.IsDeleted && p.StartDate <= now && p.EndDate >= now, cancellationToken))
            .OrderBy(p => p.DisplayOrder)
            .Select(ToDto)
            .ToList();
        return Result<IReadOnlyList<PromotionDto>>.Ok(items);
    }

    public async Task<Result<IReadOnlyList<PromotionDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = (await _promotions.FindAsync(p => !p.IsDeleted, cancellationToken))
            .OrderBy(p => p.DisplayOrder)
            .ThenByDescending(p => p.StartDate)
            .Select(ToDto)
            .ToList();
        return Result<IReadOnlyList<PromotionDto>>.Ok(items);
    }

    public async Task<Result<PromotionDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _promotions.GetByIdAsync(id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result<PromotionDto>.Failure("Promotion not found.");
        return Result<PromotionDto>.Ok(ToDto(entity));
    }

    public async Task<Result<PromotionDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        var entity = (await _promotions.FindAsync(p => p.Slug == normalized && !p.IsDeleted, cancellationToken)).FirstOrDefault();
        if (entity is null)
            return Result<PromotionDto>.Failure("Promotion not found.");
        return Result<PromotionDto>.Ok(ToDto(entity));
    }

    public async Task<Result<PromotionDto>> CreateAsync(PromotionDto dto, CancellationToken cancellationToken = default)
    {
        var slug = string.IsNullOrWhiteSpace(dto.Slug)
            ? dto.Title.Trim().ToLowerInvariant().Replace(' ', '-')
            : dto.Slug.Trim().ToLowerInvariant();

        if (await _promotions.ExistsAsync(p => p.Slug == slug && !p.IsDeleted, cancellationToken))
            return Result<PromotionDto>.Failure("A promotion with this slug already exists.");

        var entity = new Promotion
        {
            Title = dto.Title.Trim(),
            Slug = slug,
            Description = dto.Description,
            ImageUrl = dto.ImageUrl,
            Type = string.IsNullOrWhiteSpace(dto.Type) ? "Featured" : dto.Type,
            StartDate = dto.StartDate == default ? DateTime.UtcNow : dto.StartDate,
            EndDate = dto.EndDate == default ? DateTime.UtcNow.AddMonths(1) : dto.EndDate,
            IsActive = dto.IsActive,
            DisplayOrder = dto.DisplayOrder,
            DiscountPercentage = dto.DiscountPercentage
        };

        await _promotions.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<PromotionDto>.Ok(ToDto(entity), "Promotion created.");
    }

    public async Task<Result<PromotionDto>> UpdateAsync(PromotionDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _promotions.GetByIdAsync(dto.Id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result<PromotionDto>.Failure("Promotion not found.");

        var slug = string.IsNullOrWhiteSpace(dto.Slug)
            ? dto.Title.Trim().ToLowerInvariant().Replace(' ', '-')
            : dto.Slug.Trim().ToLowerInvariant();

        if (await _promotions.ExistsAsync(p => p.Slug == slug && p.Id != dto.Id && !p.IsDeleted, cancellationToken))
            return Result<PromotionDto>.Failure("A promotion with this slug already exists.");

        entity.Title = dto.Title.Trim();
        entity.Slug = slug;
        entity.Description = dto.Description;
        entity.ImageUrl = dto.ImageUrl;
        entity.Type = string.IsNullOrWhiteSpace(dto.Type) ? entity.Type : dto.Type;
        entity.StartDate = dto.StartDate;
        entity.EndDate = dto.EndDate;
        entity.IsActive = dto.IsActive;
        entity.DisplayOrder = dto.DisplayOrder;
        entity.DiscountPercentage = dto.DiscountPercentage;
        entity.UpdatedAt = DateTime.UtcNow;
        _promotions.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<PromotionDto>.Ok(ToDto(entity), "Promotion updated.");
    }

    public async Task<Result> DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _promotions.GetByIdAsync(id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result.Failure("Promotion not found.");

        entity.IsActive = false;
        entity.UpdatedAt = DateTime.UtcNow;
        _promotions.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok("Promotion deactivated.");
    }

    private static PromotionDto ToDto(Promotion p) =>
        new()
        {
            Id = p.Id,
            Title = p.Title,
            Slug = p.Slug,
            Description = p.Description,
            ImageUrl = p.ImageUrl,
            Type = p.Type,
            StartDate = p.StartDate,
            EndDate = p.EndDate,
            IsActive = p.IsActive,
            DisplayOrder = p.DisplayOrder,
            DiscountPercentage = p.DiscountPercentage
        };
}
