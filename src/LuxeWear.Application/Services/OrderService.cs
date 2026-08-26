using System.Text.Json;
using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Orders;
using LuxeWear.Application.DTOs.Shopping;
using LuxeWear.Application.Interfaces;
using LuxeWear.Application.Mappings;
using LuxeWear.Application.Options;
using LuxeWear.Domain.Entities.Catalog;
using LuxeWear.Domain.Entities.Marketing;
using LuxeWear.Domain.Entities.Orders;
using LuxeWear.Domain.Entities.Shopping;
using LuxeWear.Domain.Enums;
using LuxeWear.Domain.Constants;
using LuxeWear.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LuxeWear.Application.Services;

public class OrderService : IOrderService
{
    private readonly IRepository<Order> _orders;
    private readonly IRepository<OrderItem> _orderItems;
    private readonly IRepository<OrderStatusHistory> _history;
    private readonly IRepository<ShoppingCart> _carts;
    private readonly IRepository<CartItem> _cartItems;
    private readonly IRepository<Product> _products;
    private readonly IRepository<ProductVariant> _variants;
    private readonly IRepository<ProductImage> _images;
    private readonly IRepository<Coupon> _coupons;
    private readonly IRepository<CouponUsage> _couponUsages;
    private readonly ICouponService _couponService;
    private readonly IInvoiceService _invoiceService;
    private readonly ICommissionService _commissionService;
    private readonly INotificationService _notificationService;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly StoreSettings _settings;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        IRepository<Order> orders,
        IRepository<OrderItem> orderItems,
        IRepository<OrderStatusHistory> history,
        IRepository<ShoppingCart> carts,
        IRepository<CartItem> cartItems,
        IRepository<Product> products,
        IRepository<ProductVariant> variants,
        IRepository<ProductImage> images,
        IRepository<Coupon> coupons,
        IRepository<CouponUsage> couponUsages,
        ICouponService couponService,
        IInvoiceService invoiceService,
        ICommissionService commissionService,
        INotificationService notificationService,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        IOptions<StoreSettings> settings,
        ILogger<OrderService> logger)
    {
        _orders = orders;
        _orderItems = orderItems;
        _history = history;
        _carts = carts;
        _cartItems = cartItems;
        _products = products;
        _variants = variants;
        _images = images;
        _coupons = coupons;
        _couponUsages = couponUsages;
        _couponService = couponService;
        _invoiceService = invoiceService;
        _commissionService = commissionService;
        _notificationService = notificationService;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<Result<OrderDetailDto>> CreateFromCartAsync(string userId, PlaceOrderDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return Result<OrderDetailDto>.Failure("User must be authenticated to place an order.");

        if (_currentUser.IsInRole(Roles.Admin) || _currentUser.IsInRole(Roles.SuperAdmin))
            return Result<OrderDetailDto>.Failure("Staff accounts (Admin / SuperAdmin) cannot place storefront orders.");

        Guid createdOrderId = Guid.Empty;
        string? createdOrderNumber = null;

        try
        {
            await _unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                var cart = await FindCartAsync(userId, dto.SessionId, dto.CartId, ct);
                if (cart is null)
                    throw new OrderFlowException("Cart not found.");

                var items = (await _cartItems.FindAsync(i =>
                    i.ShoppingCartId == cart.Id && !i.IsDeleted && !i.IsSavedForLater, ct)).ToList();

                if (items.Count == 0)
                    throw new OrderFlowException("Cart is empty.");

                foreach (var item in items)
                {
                    if (item.ProductVariantId.HasValue)
                    {
                        var variant = await _variants.GetByIdAsync(item.ProductVariantId.Value, ct);
                        if (variant is null || variant.StockQuantity < item.Quantity)
                            throw new OrderFlowException($"Insufficient stock for variant of product {item.ProductId}.");
                    }
                    else
                    {
                        var product = await _products.GetByIdAsync(item.ProductId, ct);
                        if (product is null || product.StockQuantity < item.Quantity)
                            throw new OrderFlowException($"Insufficient stock for product {item.ProductId}.");
                    }
                }

                var subTotal = items.Sum(i => i.UnitPrice * i.Quantity);
                var couponCode = dto.CouponCode ?? cart.CouponCode;
                var discount = 0m;
                if (!string.IsNullOrWhiteSpace(couponCode))
                {
                    var couponResult = await _couponService.ValidateAndApplyAsync(couponCode, userId, subTotal, ct);
                    if (!couponResult.Success || couponResult.Data is not { IsValid: true })
                        throw new OrderFlowException(couponResult.Data?.Message ?? "Invalid coupon.");
                    discount = couponResult.Data.DiscountAmount;
                }

                var giftWrapCount = items.Count(i => i.GiftWrap);
                var totals = CartTotalsCalculator.Calculate(subTotal, discount, giftWrapCount, _settings);
                var billing = dto.BillingSameAsShipping || dto.BillingAddress is null ? dto.ShippingAddress : dto.BillingAddress;

                var order = new Order
                {
                    OrderNumber = GenerateOrderNumber(),
                    UserId = userId,
                    Status = OrderStatus.Placed,
                    SubTotal = totals.SubTotal,
                    DiscountAmount = totals.Discount,
                    TaxAmount = totals.Tax,
                    ShippingAmount = totals.Shipping,
                    GiftWrapAmount = totals.GiftWrap,
                    TotalAmount = totals.Total,
                    CouponCode = couponCode?.Trim().ToUpperInvariant(),
                    CouponDiscount = discount,
                    PaymentMethod = dto.PaymentMethod,
                    PaymentStatus = PaymentStatus.Pending,
                    ShippingAddressJson = JsonSerializer.Serialize(dto.ShippingAddress),
                    BillingAddressJson = JsonSerializer.Serialize(billing),
                    CustomerNotes = dto.CustomerNotes,
                    EstimatedDeliveryDate = DateTime.UtcNow.AddDays(5)
                };

                await _orders.AddAsync(order, ct);

                var taxShare = totals.SubTotal - totals.Discount > 0
                    ? totals.Tax / (totals.SubTotal - totals.Discount)
                    : 0m;

                foreach (var item in items)
                {
                    var product = await _products.GetByIdAsync(item.ProductId, ct);
                    ProductVariant? variant = item.ProductVariantId.HasValue
                        ? await _variants.GetByIdAsync(item.ProductVariantId.Value, ct)
                        : null;

                    var image = (await _images.FindAsync(i => i.ProductId == item.ProductId && !i.IsDeleted, ct))
                        .OrderByDescending(i => i.IsPrimary).ThenBy(i => i.DisplayOrder).FirstOrDefault();

                    var lineTotal = item.UnitPrice * item.Quantity;
                    var lineTax = Math.Round(lineTotal * taxShare, 2, MidpointRounding.AwayFromZero);

                    await _orderItems.AddAsync(new OrderItem
                    {
                        OrderId = order.Id,
                        ProductId = item.ProductId,
                        ProductVariantId = item.ProductVariantId,
                        ProductName = product?.Name ?? "Product",
                        Sku = variant?.Sku ?? product?.Sku ?? string.Empty,
                        Size = variant?.Size,
                        Color = variant?.Color,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        DiscountAmount = 0,
                        TaxAmount = lineTax,
                        TotalPrice = lineTotal,
                        ImageUrl = variant?.ImageUrl ?? image?.ImageUrl
                    }, ct);

                    if (variant is not null)
                    {
                        variant.StockQuantity -= item.Quantity;
                        variant.UpdatedAt = DateTime.UtcNow;
                        _variants.Update(variant);
                    }
                    else if (product is not null)
                    {
                        product.StockQuantity -= item.Quantity;
                        product.UpdatedAt = DateTime.UtcNow;
                        _products.Update(product);
                    }
                }

                await _history.AddAsync(new OrderStatusHistory
                {
                    OrderId = order.Id,
                    Status = OrderStatus.Placed,
                    Notes = "Order placed",
                    ChangedBy = userId,
                    ChangedAt = DateTime.UtcNow
                }, ct);

                if (!string.IsNullOrWhiteSpace(couponCode))
                {
                    var coupon = (await _coupons.FindAsync(c => c.Code == couponCode.Trim().ToUpperInvariant() && !c.IsDeleted, ct)).FirstOrDefault();
                    if (coupon is not null)
                    {
                        coupon.UsageCount++;
                        coupon.UpdatedAt = DateTime.UtcNow;
                        _coupons.Update(coupon);
                        await _couponUsages.AddAsync(new CouponUsage
                        {
                            CouponId = coupon.Id,
                            UserId = userId,
                            OrderId = order.Id,
                            DiscountApplied = discount,
                            UsedAt = DateTime.UtcNow
                        }, ct);
                    }
                }

                foreach (var item in items)
                    _cartItems.Remove(item);
                cart.CouponCode = null;
                cart.UpdatedAt = DateTime.UtcNow;
                _carts.Update(cart);

                createdOrderId = order.Id;
                createdOrderNumber = order.OrderNumber;
            }, cancellationToken);

            await _invoiceService.GenerateAsync(createdOrderId, cancellationToken);
            await _commissionService.CalculateForOrderAsync(createdOrderId, cancellationToken);
            await _notificationService.CreateAsync(new DTOs.Notifications.CreateNotificationDto
            {
                UserId = userId,
                Title = "Order placed",
                Message = $"Your order {createdOrderNumber} has been placed successfully.",
                Type = NotificationType.Order,
                LinkUrl = $"/Order/Details/{createdOrderId}"
            }, cancellationToken);

            _logger.LogInformation("Order {OrderNumber} created for user {UserId}", createdOrderNumber, userId);
            return await GetByIdAsync(createdOrderId, cancellationToken);
        }
        catch (OrderFlowException ex)
        {
            return Result<OrderDetailDto>.Failure(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create order for user {UserId}", userId);
            return Result<OrderDetailDto>.Failure("Failed to place order.", ex.Message);
        }
    }

    private sealed class OrderFlowException : Exception
    {
        public OrderFlowException(string message) : base(message) { }
    }

    public async Task<Result<OrderDetailDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await LoadOrderAsync(id, cancellationToken);
        if (order is null)
            return Result<OrderDetailDto>.Failure("Order not found.");
        return Result<OrderDetailDto>.Ok(OrderMapper.ToDetailDto(order));
    }

    public async Task<Result<OrderDetailDto>> GetByOrderNumberAsync(string orderNumber, CancellationToken cancellationToken = default)
    {
        var match = (await _orders.FindAsync(o => o.OrderNumber == orderNumber && !o.IsDeleted, cancellationToken)).FirstOrDefault();
        if (match is null)
            return Result<OrderDetailDto>.Failure("Order not found.");
        return await GetByIdAsync(match.Id, cancellationToken);
    }

    public async Task<Result<PagedResult<OrderDto>>> GetUserOrdersAsync(string userId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 20 : pageSize;
        var query = _orders.Query().Where(o => o.UserId == userId && !o.IsDeleted).OrderByDescending(o => o.CreatedAt);
        var total = query.Count();
        var items = query.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        foreach (var order in items)
            order.Items = (await _orderItems.FindAsync(i => i.OrderId == order.Id && !i.IsDeleted, cancellationToken)).ToList();

        return Result<PagedResult<OrderDto>>.Ok(PagedResult<OrderDto>.Create(items.Select(OrderMapper.ToDto).ToList(), total, page, pageSize));
    }

    public async Task<Result<PagedResult<OrderDto>>> GetAllAsync(int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 20 : pageSize;
        var query = _orders.Query().Where(o => !o.IsDeleted).OrderByDescending(o => o.CreatedAt);
        var total = query.Count();
        var items = query.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        foreach (var order in items)
            order.Items = (await _orderItems.FindAsync(i => i.OrderId == order.Id && !i.IsDeleted, cancellationToken)).ToList();

        return Result<PagedResult<OrderDto>>.Ok(PagedResult<OrderDto>.Create(items.Select(OrderMapper.ToDto).ToList(), total, page, pageSize));
    }

    public async Task<Result<OrderDetailDto>> UpdateStatusAsync(OrderStatusUpdateDto dto, string changedBy, CancellationToken cancellationToken = default)
    {
        var order = await _orders.GetByIdAsync(dto.OrderId, cancellationToken);
        if (order is null || order.IsDeleted)
            return Result<OrderDetailDto>.Failure("Order not found.");

        if (!OrderStatusTransitions.CanTransition(order.Status, dto.Status, dto.AdminOverride))
        {
            var allowed = string.Join(", ", OrderStatusTransitions.GetAllowedNext(order.Status));
            return Result<OrderDetailDto>.Failure(
                $"Cannot transition from {order.Status} to {dto.Status}. Allowed: {allowed}. Use admin override with notes if required.");
        }

        if (dto.AdminOverride && string.IsNullOrWhiteSpace(dto.Notes))
            return Result<OrderDetailDto>.Failure("Admin override requires notes.");

        var previous = order.Status;
        order.Status = dto.Status;
        order.UpdatedAt = DateTime.UtcNow;
        if (dto.Status == OrderStatus.Cancelled)
        {
            order.CancelledAt = DateTime.UtcNow;
            order.CancelReason = dto.Notes;
        }

        _orders.Update(order);
        await _history.AddAsync(new OrderStatusHistory
        {
            OrderId = order.Id,
            Status = dto.Status,
            Notes = dto.AdminOverride
                ? $"[Admin override from {previous}] {dto.Notes}"
                : dto.Notes,
            ChangedBy = changedBy,
            ChangedAt = DateTime.UtcNow
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.CreateAsync(new DTOs.Notifications.CreateNotificationDto
        {
            UserId = order.UserId,
            Title = "Order status updated",
            Message = $"Order {order.OrderNumber} is now {dto.Status}.",
            Type = NotificationType.Order,
            LinkUrl = $"/orders/{order.OrderNumber}"
        }, cancellationToken);

        return await GetByIdAsync(order.Id, cancellationToken);
    }

    public async Task<Result<OrderDetailDto>> CancelAsync(Guid orderId, string userId, string? reason, bool isAdmin = false, CancellationToken cancellationToken = default)
    {
        var order = await _orders.GetByIdAsync(orderId, cancellationToken);
        if (order is null || order.IsDeleted)
            return Result<OrderDetailDto>.Failure("Order not found.");

        if (!isAdmin && order.UserId != userId)
            return Result<OrderDetailDto>.Failure("You cannot cancel this order.");

        var cancellable = order.Status is OrderStatus.Placed or OrderStatus.PaymentReceived or OrderStatus.Processing or OrderStatus.Packed;
        if (!cancellable && !isAdmin)
            return Result<OrderDetailDto>.Failure($"Order in status {order.Status} cannot be cancelled.");

        return await UpdateStatusAsync(new OrderStatusUpdateDto
        {
            OrderId = orderId,
            Status = OrderStatus.Cancelled,
            Notes = reason ?? "Cancelled by user",
            AdminOverride = isAdmin && !cancellable
        }, userId, cancellationToken);
    }

    public async Task<Result<IReadOnlyList<OrderTimelineDto>>> GetTimelineAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        if (!await _orders.ExistsAsync(o => o.Id == orderId && !o.IsDeleted, cancellationToken))
            return Result<IReadOnlyList<OrderTimelineDto>>.Failure("Order not found.");

        var history = (await _history.FindAsync(h => h.OrderId == orderId && !h.IsDeleted, cancellationToken))
            .OrderBy(h => h.ChangedAt)
            .Select(OrderMapper.ToTimelineDto)
            .ToList();
        return Result<IReadOnlyList<OrderTimelineDto>>.Ok(history);
    }

    private string GenerateOrderNumber() =>
        $"{_settings.OrderNumberPrefix}{DateTime.UtcNow:yyyyMMddHHmmss}{Random.Shared.Next(100, 999)}";

    private async Task<ShoppingCart?> FindCartAsync(string userId, string? sessionId, Guid? cartId, CancellationToken cancellationToken)
    {
        if (cartId.HasValue)
            return await _carts.GetByIdAsync(cartId.Value, cancellationToken);

        var byUser = (await _carts.FindAsync(c => c.UserId == userId && !c.IsDeleted, cancellationToken))
            .OrderByDescending(c => c.UpdatedAt ?? c.CreatedAt).FirstOrDefault();
        if (byUser is not null) return byUser;

        if (!string.IsNullOrEmpty(sessionId))
            return (await _carts.FindAsync(c => c.SessionId == sessionId && !c.IsDeleted, cancellationToken))
                .OrderByDescending(c => c.UpdatedAt ?? c.CreatedAt).FirstOrDefault();

        return null;
    }

    private async Task<Order?> LoadOrderAsync(Guid id, CancellationToken cancellationToken)
    {
        var order = await _orders.GetByIdAsync(id, cancellationToken);
        if (order is null || order.IsDeleted) return null;
        order.Items = (await _orderItems.FindAsync(i => i.OrderId == id && !i.IsDeleted, cancellationToken)).ToList();
        order.StatusHistory = (await _history.FindAsync(h => h.OrderId == id && !h.IsDeleted, cancellationToken)).ToList();
        return order;
    }
}

public class CheckoutService : ICheckoutService
{
    private readonly ICartService _cartService;
    private readonly IRepository<ShoppingCart> _carts;
    private readonly IRepository<CartItem> _cartItems;
    private readonly ICouponService _couponService;
    private readonly StoreSettings _settings;

    public CheckoutService(
        ICartService cartService,
        IRepository<ShoppingCart> carts,
        IRepository<CartItem> cartItems,
        ICouponService couponService,
        IOptions<StoreSettings> settings)
    {
        _cartService = cartService;
        _carts = carts;
        _cartItems = cartItems;
        _couponService = couponService;
        _settings = settings.Value;
    }

    public async Task<Result<CheckoutDto>> PrepareCheckoutAsync(string? userId, string? sessionId, CancellationToken cancellationToken = default)
    {
        var cartResult = await _cartService.GetCartAsync(userId, sessionId, cancellationToken);
        if (!cartResult.Success || cartResult.Data is null)
            return Result<CheckoutDto>.Failure(cartResult.Message ?? "Unable to load cart.");

        var cart = cartResult.Data;
        if (cart.Items.Count == 0)
            return Result<CheckoutDto>.Failure("Cart is empty.");

        return Result<CheckoutDto>.Ok(new CheckoutDto
        {
            CartId = cart.Id,
            CouponCode = cart.CouponCode,
            SubTotal = cart.SubTotal,
            Discount = cart.Discount,
            Tax = cart.Tax,
            Shipping = cart.Shipping,
            GiftWrap = cart.GiftWrap,
            Total = cart.Total
        });
    }

    public Task<Result<CheckoutDto>> ValidateStepAsync(CheckoutDto checkout, string step, CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();
        switch (step.Trim().ToLowerInvariant())
        {
            case "address":
                ValidateAddress(checkout.ShippingAddress, "Shipping", errors);
                if (!checkout.BillingSameAsShipping)
                    ValidateAddress(checkout.BillingAddress ?? new CheckoutAddressDto(), "Billing", errors);
                break;
            case "delivery":
                if (string.IsNullOrWhiteSpace(checkout.DeliveryOption))
                    errors.Add("Delivery option is required.");
                break;
            case "payment":
                if (!Enum.IsDefined(typeof(PaymentMethod), checkout.PaymentMethod))
                    errors.Add("Invalid payment method.");
                break;
            case "review":
                ValidateAddress(checkout.ShippingAddress, "Shipping", errors);
                if (checkout.CartId == Guid.Empty)
                    errors.Add("Cart is required.");
                if (checkout.Total <= 0)
                    errors.Add("Order total must be greater than zero.");
                break;
            default:
                errors.Add($"Unknown checkout step '{step}'.");
                break;
        }

        return Task.FromResult(errors.Count > 0
            ? Result<CheckoutDto>.Failure(errors)
            : Result<CheckoutDto>.Ok(checkout, $"Step '{step}' is valid."));
    }

    public async Task<Result<CartTotals>> CalculateTotalsAsync(Guid cartId, string? couponCode = null, CancellationToken cancellationToken = default)
    {
        var cart = await _carts.GetByIdAsync(cartId, cancellationToken);
        if (cart is null || cart.IsDeleted)
            return Result<CartTotals>.Failure("Cart not found.");

        var items = await _cartItems.FindAsync(i => i.ShoppingCartId == cartId && !i.IsDeleted && !i.IsSavedForLater, cancellationToken);
        var subTotal = items.Sum(i => i.UnitPrice * i.Quantity);
        var discount = 0m;
        var code = couponCode ?? cart.CouponCode;
        if (!string.IsNullOrWhiteSpace(code))
        {
            var coupon = await _couponService.ValidateAndApplyAsync(code, cart.UserId, subTotal, cancellationToken);
            if (coupon.Success && coupon.Data is { IsValid: true })
                discount = coupon.Data.DiscountAmount;
        }

        var giftWrapCount = items.Count(i => i.GiftWrap);
        var totals = CartTotalsCalculator.Calculate(subTotal, discount, giftWrapCount, _settings);
        return Result<CartTotals>.Ok(totals);
    }

    private static void ValidateAddress(CheckoutAddressDto address, string label, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(address.FullName)) errors.Add($"{label} full name is required.");
        if (string.IsNullOrWhiteSpace(address.Phone)) errors.Add($"{label} phone is required.");
        if (string.IsNullOrWhiteSpace(address.AddressLine1)) errors.Add($"{label} address is required.");
        if (string.IsNullOrWhiteSpace(address.City)) errors.Add($"{label} city is required.");
        if (string.IsNullOrWhiteSpace(address.State)) errors.Add($"{label} state is required.");
        if (string.IsNullOrWhiteSpace(address.PostalCode)) errors.Add($"{label} postal code is required.");
        if (string.IsNullOrWhiteSpace(address.Country)) errors.Add($"{label} country is required.");
    }
}
