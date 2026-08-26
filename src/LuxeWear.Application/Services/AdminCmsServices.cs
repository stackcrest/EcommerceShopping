using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Admin;
using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.DTOs.Notifications;
using LuxeWear.Application.DTOs.Orders;
using LuxeWear.Application.Interfaces;
using LuxeWear.Application.Mappings;
using LuxeWear.Application.Options;
using LuxeWear.Domain.Entities.Blog;
using LuxeWear.Domain.Entities.Catalog;
using LuxeWear.Domain.Entities.Cms;
using LuxeWear.Domain.Entities.Finance;
using LuxeWear.Domain.Entities.Identity;
using LuxeWear.Domain.Entities.Logging;
using LuxeWear.Domain.Entities.Orders;
using LuxeWear.Domain.Entities.Shopping;
using LuxeWear.Domain.Enums;
using LuxeWear.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LuxeWear.Application.Services;

public class InvoiceService : IInvoiceService
{
    private readonly IRepository<Invoice> _invoices;
    private readonly IRepository<Order> _orders;
    private readonly IRepository<OrderItem> _orderItems;
    private readonly IUnitOfWork _unitOfWork;
    private readonly StoreSettings _settings;

    public InvoiceService(
        IRepository<Invoice> invoices,
        IRepository<Order> orders,
        IRepository<OrderItem> orderItems,
        IUnitOfWork unitOfWork,
        IOptions<StoreSettings> settings)
    {
        _invoices = invoices;
        _orders = orders;
        _orderItems = orderItems;
        _unitOfWork = unitOfWork;
        _settings = settings.Value;
    }

    public async Task<Result<InvoiceDto>> GenerateAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var existing = (await _invoices.FindAsync(i => i.OrderId == orderId && !i.IsDeleted, cancellationToken)).FirstOrDefault();
        if (existing is not null)
        {
            var orderExisting = await _orders.GetByIdAsync(orderId, cancellationToken);
            orderExisting!.Items = (await _orderItems.FindAsync(i => i.OrderId == orderId && !i.IsDeleted, cancellationToken)).ToList();
            return Result<InvoiceDto>.Ok(OrderMapper.ToInvoiceDto(existing, orderExisting));
        }

        var order = await _orders.GetByIdAsync(orderId, cancellationToken);
        if (order is null || order.IsDeleted)
            return Result<InvoiceDto>.Failure("Order not found.");

        order.Items = (await _orderItems.FindAsync(i => i.OrderId == orderId && !i.IsDeleted, cancellationToken)).ToList();

        var invoiceNumber = $"{_settings.InvoiceNumberPrefix}-{DateTime.UtcNow:yyyyMMdd}-{order.OrderNumber}";
        var invoice = new Invoice
        {
            OrderId = orderId,
            InvoiceNumber = invoiceNumber,
            InvoiceDate = DateTime.UtcNow,
            QrCodeData = $"INVOICE:{invoiceNumber}|ORDER:{order.OrderNumber}|TOTAL:{order.TotalAmount:F2}",
            SubTotal = order.SubTotal,
            TaxTotal = order.TaxAmount,
            ShippingTotal = order.ShippingAmount,
            DiscountTotal = order.DiscountAmount,
            GrandTotal = order.TotalAmount
        };

        await _invoices.AddAsync(invoice, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // PDF generation is handled by Infrastructure (QuestPDF) via a separate pipeline/event.
        return Result<InvoiceDto>.Ok(OrderMapper.ToInvoiceDto(invoice, order), "Invoice generated.");
    }

    public async Task<Result<InvoiceDto>> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var invoice = (await _invoices.FindAsync(i => i.OrderId == orderId && !i.IsDeleted, cancellationToken)).FirstOrDefault();
        if (invoice is null)
            return Result<InvoiceDto>.Failure("Invoice not found.");

        var order = await _orders.GetByIdAsync(orderId, cancellationToken);
        if (order is not null)
            order.Items = (await _orderItems.FindAsync(i => i.OrderId == orderId && !i.IsDeleted, cancellationToken)).ToList();

        return Result<InvoiceDto>.Ok(OrderMapper.ToInvoiceDto(invoice, order));
    }

    public async Task<Result<InvoiceDto>> GetByInvoiceNumberAsync(string invoiceNumber, CancellationToken cancellationToken = default)
    {
        var invoice = (await _invoices.FindAsync(i => i.InvoiceNumber == invoiceNumber && !i.IsDeleted, cancellationToken)).FirstOrDefault();
        if (invoice is null)
            return Result<InvoiceDto>.Failure("Invoice not found.");
        return await GetByOrderIdAsync(invoice.OrderId, cancellationToken);
    }
}

public class CommissionService : ICommissionService
{
    private readonly IRepository<CommissionRule> _rules;
    private readonly IRepository<CommissionTransaction> _transactions;
    private readonly IRepository<Order> _orders;
    private readonly IRepository<OrderItem> _orderItems;
    private readonly IRepository<Product> _products;
    private readonly IUnitOfWork _unitOfWork;

    public CommissionService(
        IRepository<CommissionRule> rules,
        IRepository<CommissionTransaction> transactions,
        IRepository<Order> orders,
        IRepository<OrderItem> orderItems,
        IRepository<Product> products,
        IUnitOfWork unitOfWork)
    {
        _rules = rules;
        _transactions = transactions;
        _orders = orders;
        _orderItems = orderItems;
        _products = products;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<decimal>> CalculateForOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await _orders.GetByIdAsync(orderId, cancellationToken);
        if (order is null || order.IsDeleted)
            return Result<decimal>.Failure("Order not found.");

        var items = await _orderItems.FindAsync(i => i.OrderId == orderId && !i.IsDeleted, cancellationToken);
        var now = DateTime.UtcNow;
        var rules = (await _rules.FindAsync(r => r.IsActive && !r.IsDeleted && r.StartDate <= now && (r.EndDate == null || r.EndDate >= now), cancellationToken))
            .OrderByDescending(r => r.Priority)
            .ToList();

        decimal totalCommission = 0m;
        foreach (var item in items)
        {
            var product = await _products.GetByIdAsync(item.ProductId, cancellationToken);
            if (product is null) continue;

            var rule = rules.FirstOrDefault(r =>
                           r.Type == CommissionType.Product && r.ProductId == product.Id)
                       ?? rules.FirstOrDefault(r =>
                           r.Type == CommissionType.Brand && r.BrandId == product.BrandId)
                       ?? rules.FirstOrDefault(r =>
                           r.Type == CommissionType.Category && r.CategoryId == product.CategoryId)
                       ?? rules.FirstOrDefault(r => r.Type == CommissionType.Promotional)
                       ?? rules.FirstOrDefault();

            var percentage = rule?.Percentage ?? 0m;
            var fixedAmount = rule?.FixedAmount ?? 0m;
            var amount = Math.Round(item.TotalPrice * (percentage / 100m) + fixedAmount, 2, MidpointRounding.AwayFromZero);

            await _transactions.AddAsync(new CommissionTransaction
            {
                OrderId = orderId,
                OrderItemId = item.Id,
                CommissionRuleId = rule?.Id,
                Amount = amount,
                Percentage = percentage,
                ProductId = product.Id,
                CalculatedAt = DateTime.UtcNow,
                Status = "Pending"
            }, cancellationToken);

            totalCommission += amount;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<decimal>.Ok(totalCommission, "Commission calculated.");
    }

    public async Task<Result<IReadOnlyList<CommissionReportDto>>> GetReportAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var transactions = await _transactions.FindAsync(t =>
            !t.IsDeleted && t.CalculatedAt >= from && t.CalculatedAt <= to, cancellationToken);

        var productIds = transactions.Select(t => t.ProductId).Distinct().ToList();
        var products = (await _products.FindAsync(p => productIds.Contains(p.Id), cancellationToken)).ToDictionary(p => p.Id);

        var report = transactions
            .GroupBy(t => t.ProductId)
            .Select(g =>
            {
                products.TryGetValue(g.Key, out var product);
                return new CommissionReportDto
                {
                    ProductId = g.Key,
                    ProductName = product?.Name,
                    TotalSales = g.Sum(x => x.Amount / Math.Max(0.01m, x.Percentage / 100m)),
                    CommissionAmount = g.Sum(x => x.Amount),
                    AveragePercentage = g.Average(x => x.Percentage),
                    TransactionCount = g.Count(),
                    From = from,
                    To = to
                };
            })
            .OrderByDescending(r => r.CommissionAmount)
            .ToList();

        return Result<IReadOnlyList<CommissionReportDto>>.Ok(report);
    }
}

public class NotificationService : INotificationService
{
    private readonly IRepository<Notification> _notifications;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationService(IRepository<Notification> notifications, IUnitOfWork unitOfWork)
    {
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<NotificationDto>> CreateAsync(CreateNotificationDto dto, CancellationToken cancellationToken = default)
    {
        var entity = new Notification
        {
            UserId = dto.UserId,
            Title = dto.Title,
            Message = dto.Message,
            Type = dto.Type,
            LinkUrl = dto.LinkUrl
        };

        await _notifications.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<NotificationDto>.Ok(ToDto(entity));
    }

    public async Task<Result<IReadOnlyList<NotificationDto>>> GetUserNotificationsAsync(string userId, bool unreadOnly = false, CancellationToken cancellationToken = default)
    {
        var items = (await _notifications.FindAsync(n =>
                n.UserId == userId && !n.IsDeleted && (!unreadOnly || !n.IsRead), cancellationToken))
            .OrderByDescending(n => n.CreatedAt)
            .Select(ToDto)
            .ToList();
        return Result<IReadOnlyList<NotificationDto>>.Ok(items);
    }

    public async Task<Result> MarkAsReadAsync(Guid notificationId, string userId, CancellationToken cancellationToken = default)
    {
        var entity = await _notifications.GetByIdAsync(notificationId, cancellationToken);
        if (entity is null || entity.IsDeleted || entity.UserId != userId)
            return Result.Failure("Notification not found.");

        entity.IsRead = true;
        entity.ReadAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;
        _notifications.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok();
    }

    public async Task<Result> MarkAllAsReadAsync(string userId, CancellationToken cancellationToken = default)
    {
        var items = await _notifications.FindAsync(n => n.UserId == userId && !n.IsRead && !n.IsDeleted, cancellationToken);
        foreach (var item in items)
        {
            item.IsRead = true;
            item.ReadAt = DateTime.UtcNow;
            item.UpdatedAt = DateTime.UtcNow;
            _notifications.Update(item);
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok("All notifications marked as read.");
    }

    private static NotificationDto ToDto(Notification n) =>
        new()
        {
            Id = n.Id,
            UserId = n.UserId,
            Title = n.Title,
            Message = n.Message,
            Type = n.Type,
            LinkUrl = n.LinkUrl,
            IsRead = n.IsRead,
            ReadAt = n.ReadAt,
            CreatedAt = n.CreatedAt
        };
}

public class AdminDashboardService : IAdminDashboardService
{
    private readonly IRepository<Order> _orders;
    private readonly IRepository<UserProfile> _profiles;
    private readonly IRepository<Product> _products;
    private readonly IRepository<ShoppingCart> _carts;
    private readonly IRepository<CartItem> _cartItems;

    public AdminDashboardService(
        IRepository<Order> orders,
        IRepository<UserProfile> profiles,
        IRepository<Product> products,
        IRepository<ShoppingCart> carts,
        IRepository<CartItem> cartItems)
    {
        _orders = orders;
        _profiles = profiles;
        _products = products;
        _carts = carts;
        _cartItems = cartItems;
    }

    public async Task<Result<DashboardStatsDto>> GetStatsAsync(DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default)
    {
        var start = from ?? DateTime.UtcNow.AddDays(-30);
        var end = to ?? DateTime.UtcNow;

        var orders = await _orders.FindAsync(o => !o.IsDeleted && o.CreatedAt >= start && o.CreatedAt <= end, cancellationToken);
        var completed = orders.Where(o => o.Status is not OrderStatus.Cancelled and not OrderStatus.Refunded).ToList();
        var profiles = await _profiles.FindAsync(p => !p.IsDeleted, cancellationToken);
        var products = await _products.FindAsync(p => !p.IsDeleted, cancellationToken);
        var carts = await _carts.FindAsync(c => !c.IsDeleted, cancellationToken);

        var cartsWithItems = 0;
        var abandoned = 0;
        foreach (var cart in carts)
        {
            var hasItems = await _cartItems.ExistsAsync(i => i.ShoppingCartId == cart.Id && !i.IsDeleted && !i.IsSavedForLater, cancellationToken);
            if (!hasItems) continue;
            cartsWithItems++;
            var converted = orders.Any(o => o.UserId == cart.UserId && o.CreatedAt >= cart.CreatedAt);
            if (!converted) abandoned++;
        }

        var visitorsProxy = Math.Max(1, profiles.Count + (int)products.Sum(p => (long)p.ViewCount));
        var conversionRate = visitorsProxy == 0 ? 0 : Math.Round(completed.Count / (decimal)visitorsProxy * 100m, 2);
        var abandonmentRate = cartsWithItems == 0 ? 0 : Math.Round(abandoned / (decimal)cartsWithItems * 100m, 2);

        var stats = new DashboardStatsDto
        {
            TotalSales = completed.Sum(o => o.TotalAmount),
            Revenue = completed.Sum(o => o.TotalAmount - o.TaxAmount - o.ShippingAmount),
            Orders = completed.Count,
            Customers = profiles.Count,
            ActiveUsers = profiles.Count(p => p.IsActive && p.LastLoginAt >= start),
            NewUsers = profiles.Count(p => p.CreatedAt >= start && p.CreatedAt <= end),
            ProductViews = products.Sum(p => (long)p.ViewCount),
            ConversionRate = conversionRate,
            CartAbandonment = abandonmentRate,
            LowStockCount = products.Count(p => p.IsActive && p.StockQuantity <= p.LowStockThreshold)
        };

        return Result<DashboardStatsDto>.Ok(stats);
    }

    public async Task<Result<IReadOnlyList<SalesChartDto>>> GetSalesChartAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var orders = await _orders.FindAsync(o =>
            !o.IsDeleted &&
            o.CreatedAt >= from &&
            o.CreatedAt <= to &&
            o.Status != OrderStatus.Cancelled, cancellationToken);

        var chart = orders
            .GroupBy(o => o.CreatedAt.Date)
            .OrderBy(g => g.Key)
            .Select(g => new SalesChartDto
            {
                Date = g.Key,
                Label = g.Key.ToString("dd MMM"),
                Sales = g.Sum(o => o.TotalAmount),
                OrderCount = g.Count()
            })
            .ToList();

        return Result<IReadOnlyList<SalesChartDto>>.Ok(chart);
    }
}

public class ReviewService : IReviewService
{
    private readonly IRepository<ProductReview> _reviews;
    private readonly IRepository<Product> _products;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ReviewService> _logger;

    public ReviewService(
        IRepository<ProductReview> reviews,
        IRepository<Product> products,
        IUnitOfWork unitOfWork,
        ILogger<ReviewService> logger)
    {
        _reviews = reviews;
        _products = products;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<ProductReviewDto>> CreateAsync(string userId, ReviewCreateDto dto, CancellationToken cancellationToken = default)
    {
        var product = await _products.GetByIdAsync(dto.ProductId, cancellationToken);
        if (product is null || product.IsDeleted)
            return Result<ProductReviewDto>.Failure("Product not found.");

        if (await _reviews.ExistsAsync(r => r.ProductId == dto.ProductId && r.UserId == userId && !r.IsDeleted, cancellationToken))
            return Result<ProductReviewDto>.Failure("You have already reviewed this product.");

        var review = new ProductReview
        {
            ProductId = dto.ProductId,
            UserId = userId,
            Rating = dto.Rating,
            Title = dto.Title,
            Comment = dto.Comment,
            ImageUrls = dto.ImageUrls,
            IsRecommended = dto.IsRecommended,
            IsApproved = false
        };

        await _reviews.AddAsync(review, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Review created for product {ProductId} by {UserId}", dto.ProductId, userId);
        return Result<ProductReviewDto>.Ok(ProductMapper.ToReviewDto(review), "Review submitted for moderation.");
    }

    public async Task<Result<ProductReviewDto>> ModerateAsync(Guid reviewId, bool approve, string? adminReply = null, CancellationToken cancellationToken = default)
    {
        var review = await _reviews.GetByIdAsync(reviewId, cancellationToken);
        if (review is null || review.IsDeleted)
            return Result<ProductReviewDto>.Failure("Review not found.");

        review.IsApproved = approve;
        if (!string.IsNullOrWhiteSpace(adminReply))
        {
            review.AdminReply = adminReply;
            review.RepliedAt = DateTime.UtcNow;
        }
        review.UpdatedAt = DateTime.UtcNow;
        _reviews.Update(review);

        var product = await _products.GetByIdAsync(review.ProductId, cancellationToken);
        if (product is not null)
        {
            var approved = await _reviews.FindAsync(r => r.ProductId == product.Id && r.IsApproved && !r.IsDeleted, cancellationToken);
            product.ReviewCount = approved.Count;
            product.AverageRating = approved.Count == 0 ? 0 : Math.Round((decimal)approved.Average(r => r.Rating), 2);
            product.UpdatedAt = DateTime.UtcNow;
            _products.Update(product);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<ProductReviewDto>.Ok(ProductMapper.ToReviewDto(review), approve ? "Review approved." : "Review rejected.");
    }

    public async Task<Result<IReadOnlyList<ProductReviewDto>>> GetByProductAsync(Guid productId, bool approvedOnly = true, CancellationToken cancellationToken = default)
    {
        var items = (await _reviews.FindAsync(r =>
                r.ProductId == productId && !r.IsDeleted && (!approvedOnly || r.IsApproved), cancellationToken))
            .OrderByDescending(r => r.CreatedAt)
            .Select(ProductMapper.ToReviewDto)
            .ToList();
        return Result<IReadOnlyList<ProductReviewDto>>.Ok(items);
    }

    public async Task<Result<IReadOnlyList<ProductReviewDto>>> GetAllAsync(bool? approved = null, CancellationToken cancellationToken = default)
    {
        var items = (await _reviews.FindAsync(r =>
                !r.IsDeleted && (!approved.HasValue || r.IsApproved == approved.Value), cancellationToken))
            .OrderByDescending(r => r.CreatedAt)
            .Select(ProductMapper.ToReviewDto)
            .ToList();
        return Result<IReadOnlyList<ProductReviewDto>>.Ok(items);
    }
}

public class CmsService : ICmsService
{
    private readonly IRepository<Banner> _banners;
    private readonly IRepository<CmsPage> _pages;
    private readonly IRepository<Faq> _faqs;
    private readonly IRepository<Testimonial> _testimonials;
    private readonly IRepository<Menu> _menus;
    private readonly IRepository<MenuItem> _menuItems;
    private readonly IRepository<ThemeSetting> _themeSettings;
    private readonly IRepository<WebsiteSetting> _websiteSettings;
    private readonly IRepository<Product> _products;
    private readonly IRepository<Brand> _brands;
    private readonly IRepository<Category> _categories;
    private readonly IRepository<Collection> _collections;
    private readonly IRepository<BlogPost> _posts;
    private readonly IUnitOfWork _unitOfWork;

    public CmsService(
        IRepository<Banner> banners,
        IRepository<CmsPage> pages,
        IRepository<Faq> faqs,
        IRepository<Testimonial> testimonials,
        IRepository<Menu> menus,
        IRepository<MenuItem> menuItems,
        IRepository<ThemeSetting> themeSettings,
        IRepository<WebsiteSetting> websiteSettings,
        IRepository<Product> products,
        IRepository<Brand> brands,
        IRepository<Category> categories,
        IRepository<Collection> collections,
        IRepository<BlogPost> posts,
        IUnitOfWork unitOfWork)
    {
        _banners = banners;
        _pages = pages;
        _faqs = faqs;
        _testimonials = testimonials;
        _menus = menus;
        _menuItems = menuItems;
        _themeSettings = themeSettings;
        _websiteSettings = websiteSettings;
        _products = products;
        _brands = brands;
        _categories = categories;
        _collections = collections;
        _posts = posts;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<HomepageDto>> GetHomepageAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var banners = (await _banners.FindAsync(b =>
            b.IsActive && !b.IsDeleted &&
            (b.StartDate == null || b.StartDate <= now) &&
            (b.EndDate == null || b.EndDate >= now), cancellationToken))
            .OrderBy(b => b.DisplayOrder)
            .ToList();

        var featuredProducts = _products.Query()
            .Where(p => p.IsActive && !p.IsDeleted && p.IsFeatured)
            .OrderByDescending(p => p.CreatedAt)
            .Take(8)
            .ToList()
            .Select(p => ProductMapper.ToListDto(p))
            .ToList();

        var newArrivals = _products.Query()
            .Where(p => p.IsActive && !p.IsDeleted && p.IsNewArrival)
            .OrderByDescending(p => p.CreatedAt)
            .Take(8)
            .ToList()
            .Select(p => ProductMapper.ToListDto(p))
            .ToList();

        var brands = (await _brands.FindAsync(b => b.IsFeatured && b.IsActive && !b.IsDeleted, cancellationToken))
            .OrderBy(b => b.DisplayOrder)
            .Select(ProductMapper.ToBrandDto)
            .ToList();

        var categories = (await _categories.FindAsync(c => c.IsFeatured && c.IsActive && !c.IsDeleted, cancellationToken))
            .OrderBy(c => c.DisplayOrder)
            .Select(ProductMapper.ToCategoryDto)
            .ToList();

        var collections = (await _collections.FindAsync(c => c.IsFeatured && c.IsActive && !c.IsDeleted, cancellationToken))
            .OrderBy(c => c.Name)
            .Select(ProductMapper.ToCollectionDto)
            .ToList();

        var testimonials = (await _testimonials.FindAsync(t => t.IsApproved && !t.IsDeleted, cancellationToken))
            .OrderBy(t => t.DisplayOrder)
            .Select(t => new TestimonialDto
            {
                Id = t.Id,
                CustomerName = t.CustomerName,
                AvatarUrl = t.AvatarUrl,
                Content = t.Content,
                Rating = t.Rating,
                IsApproved = t.IsApproved,
                DisplayOrder = t.DisplayOrder
            }).ToList();

        var posts = _posts.Query()
            .Where(p => p.IsPublished && !p.IsDeleted)
            .OrderByDescending(p => p.PublishedAt)
            .Take(3)
            .ToList()
            .Select(p => new BlogPostDto
            {
                Id = p.Id,
                Title = p.Title,
                Slug = p.Slug,
                Excerpt = p.Excerpt,
                Content = p.Content,
                FeaturedImageUrl = p.FeaturedImageUrl,
                AuthorName = p.AuthorName,
                IsPublished = p.IsPublished,
                PublishedAt = p.PublishedAt,
                ViewCount = p.ViewCount,
                MetaTitle = p.MetaTitle,
                MetaDescription = p.MetaDescription
            }).ToList();

        var theme = (await _themeSettings.FindAsync(t => !t.IsDeleted, cancellationToken))
            .ToDictionary(t => t.Key, t => t.Value);
        var websiteList = await _websiteSettings.FindAsync(w => !w.IsDeleted, cancellationToken);
        var website = websiteList
            .GroupBy(w => w.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.UpdatedAt ?? x.CreatedAt).First().Value, StringComparer.OrdinalIgnoreCase);

        // Always load layout through the dedicated API so SuperAdmin saves and storefront stay in sync.
        var layoutResult = await GetHomePageLayoutAsync(cancellationToken);
        var layout = layoutResult.Data ?? HomePageLayoutConfig.CreateDefault();

        // Expand product pools based on the highest section demand so config can raise counts.
        var maxFeatured = layout.Sections
            .Where(s => s.IsVisible && (s.ProductSource == "featured" || s.FallbackProductSource == "featured"
                || s.SectionType is HomePageSectionTypes.CategoryProductGroups))
            .Select(s => Math.Max(s.ProductsToShow * Math.Max(1, s.MaxGroups), s.ProductsToShow))
            .DefaultIfEmpty(8)
            .Max();
        var maxNew = layout.Sections
            .Where(s => s.IsVisible && (s.ProductSource == "newArrivals" || s.FallbackProductSource == "newArrivals"))
            .Select(s => s.ProductsToShow)
            .DefaultIfEmpty(8)
            .Max();

        if (maxFeatured > featuredProducts.Count)
        {
            featuredProducts = _products.Query()
                .Where(p => p.IsActive && !p.IsDeleted && p.IsFeatured)
                .OrderByDescending(p => p.CreatedAt)
                .Take(Math.Clamp(maxFeatured, 1, 48))
                .ToList()
                .Select(p => ProductMapper.ToListDto(p))
                .ToList();
        }

        if (maxNew > newArrivals.Count)
        {
            newArrivals = _products.Query()
                .Where(p => p.IsActive && !p.IsDeleted && p.IsNewArrival)
                .OrderByDescending(p => p.CreatedAt)
                .Take(Math.Clamp(maxNew, 1, 48))
                .ToList()
                .Select(p => ProductMapper.ToListDto(p))
                .ToList();
        }

        return Result<HomepageDto>.Ok(new HomepageDto
        {
            HeroBanners = banners.Where(b => b.Type == BannerType.Hero).Select(ToBannerDto).ToList(),
            PromoBanners = banners.Where(b => b.Type != BannerType.Hero).Select(ToBannerDto).ToList(),
            FeaturedProducts = featuredProducts,
            NewArrivals = newArrivals,
            FeaturedBrands = brands,
            FeaturedCategories = categories,
            FeaturedCollections = collections,
            Testimonials = testimonials,
            LatestPosts = posts,
            ThemeSettings = theme,
            WebsiteSettings = website,
            Layout = layout
        });
    }

    public async Task<Result<CmsPageDto>> GetPageBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        var page = (await _pages.FindAsync(p => p.Slug == normalized && p.IsPublished && !p.IsDeleted, cancellationToken)).FirstOrDefault();
        if (page is null)
            return Result<CmsPageDto>.Failure("Page not found.");

        return Result<CmsPageDto>.Ok(ToPageDto(page));
    }

    public async Task<Result<CmsPageDto>> GetPageByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var page = await _pages.GetByIdAsync(id, cancellationToken);
        if (page is null || page.IsDeleted)
            return Result<CmsPageDto>.Failure("Page not found.");
        return Result<CmsPageDto>.Ok(ToPageDto(page));
    }

    public async Task<Result<IReadOnlyList<CmsPageDto>>> GetPagesAsync(CancellationToken cancellationToken = default)
    {
        var items = (await _pages.FindAsync(p => !p.IsDeleted, cancellationToken))
            .OrderBy(p => p.Title)
            .Select(ToPageDto)
            .ToList();
        return Result<IReadOnlyList<CmsPageDto>>.Ok(items);
    }

    public async Task<Result<CmsPageDto>> CreatePageAsync(CmsPageDto dto, CancellationToken cancellationToken = default)
    {
        var slug = string.IsNullOrWhiteSpace(dto.Slug)
            ? dto.Title.Trim().ToLowerInvariant().Replace(' ', '-')
            : dto.Slug.Trim().ToLowerInvariant();

        if (await _pages.ExistsAsync(p => p.Slug == slug && !p.IsDeleted, cancellationToken))
            return Result<CmsPageDto>.Failure("A page with this slug already exists.");

        var entity = new CmsPage
        {
            Title = dto.Title.Trim(),
            Slug = slug,
            Content = dto.Content ?? string.Empty,
            MetaTitle = dto.MetaTitle,
            MetaDescription = dto.MetaDescription,
            IsPublished = dto.IsPublished,
            PublishedAt = dto.IsPublished ? (dto.PublishedAt ?? DateTime.UtcNow) : null,
            Template = dto.Template
        };

        await _pages.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<CmsPageDto>.Ok(ToPageDto(entity), "Page created.");
    }

    public async Task<Result<CmsPageDto>> UpdatePageAsync(CmsPageDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _pages.GetByIdAsync(dto.Id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result<CmsPageDto>.Failure("Page not found.");

        var slug = string.IsNullOrWhiteSpace(dto.Slug)
            ? dto.Title.Trim().ToLowerInvariant().Replace(' ', '-')
            : dto.Slug.Trim().ToLowerInvariant();

        if (await _pages.ExistsAsync(p => p.Slug == slug && p.Id != dto.Id && !p.IsDeleted, cancellationToken))
            return Result<CmsPageDto>.Failure("A page with this slug already exists.");

        entity.Title = dto.Title.Trim();
        entity.Slug = slug;
        entity.Content = dto.Content ?? string.Empty;
        entity.MetaTitle = dto.MetaTitle;
        entity.MetaDescription = dto.MetaDescription;
        entity.IsPublished = dto.IsPublished;
        entity.PublishedAt = dto.IsPublished ? (dto.PublishedAt ?? entity.PublishedAt ?? DateTime.UtcNow) : null;
        entity.Template = dto.Template;
        entity.UpdatedAt = DateTime.UtcNow;
        _pages.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<CmsPageDto>.Ok(ToPageDto(entity), "Page updated.");
    }

    public async Task<Result<IReadOnlyList<FaqDto>>> GetFaqsAsync(CancellationToken cancellationToken = default)
    {
        var items = (await _faqs.FindAsync(f => f.IsActive && !f.IsDeleted, cancellationToken))
            .OrderBy(f => f.DisplayOrder)
            .Select(f => new FaqDto
            {
                Id = f.Id,
                Question = f.Question,
                Answer = f.Answer,
                Category = f.Category,
                DisplayOrder = f.DisplayOrder,
                IsActive = f.IsActive
            }).ToList();
        return Result<IReadOnlyList<FaqDto>>.Ok(items);
    }

    public async Task<Result<FaqDto>> CreateFaqAsync(FaqDto dto, CancellationToken cancellationToken = default)
    {
        var entity = new Faq
        {
            Question = dto.Question.Trim(),
            Answer = dto.Answer.Trim(),
            Category = dto.Category,
            DisplayOrder = dto.DisplayOrder,
            IsActive = dto.IsActive
        };
        await _faqs.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        dto.Id = entity.Id;
        return Result<FaqDto>.Ok(dto, "FAQ created.");
    }

    public async Task<Result<IReadOnlyList<TestimonialDto>>> GetTestimonialsAsync(CancellationToken cancellationToken = default)
    {
        var items = (await _testimonials.FindAsync(t => t.IsApproved && !t.IsDeleted, cancellationToken))
            .OrderBy(t => t.DisplayOrder)
            .Select(t => new TestimonialDto
            {
                Id = t.Id,
                CustomerName = t.CustomerName,
                AvatarUrl = t.AvatarUrl,
                Content = t.Content,
                Rating = t.Rating,
                IsApproved = t.IsApproved,
                DisplayOrder = t.DisplayOrder
            }).ToList();
        return Result<IReadOnlyList<TestimonialDto>>.Ok(items);
    }

    public async Task<Result<IReadOnlyList<MenuDto>>> GetMenusAsync(bool activeOnly = true, CancellationToken cancellationToken = default)
    {
        var menus = await _menus.FindAsync(m => !m.IsDeleted && (!activeOnly || m.IsActive), cancellationToken);
        var result = new List<MenuDto>();
        foreach (var menu in menus.OrderBy(m => m.Name))
        {
            var items = (await _menuItems.FindAsync(i => i.MenuId == menu.Id && !i.IsDeleted, cancellationToken)).ToList();
            result.Add(new MenuDto
            {
                Id = menu.Id,
                Name = menu.Name,
                Location = menu.Location,
                IsActive = menu.IsActive,
                Items = BuildMenuTree(items)
            });
        }
        return Result<IReadOnlyList<MenuDto>>.Ok(result);
    }

    public async Task<Result<MenuDto>> GetMenuByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var menu = await _menus.GetByIdAsync(id, cancellationToken);
        if (menu is null || menu.IsDeleted)
            return Result<MenuDto>.Failure("Menu not found.");

        var items = (await _menuItems.FindAsync(i => i.MenuId == menu.Id && !i.IsDeleted, cancellationToken)).ToList();
        return Result<MenuDto>.Ok(new MenuDto
        {
            Id = menu.Id,
            Name = menu.Name,
            Location = menu.Location,
            IsActive = menu.IsActive,
            Items = BuildMenuTree(items)
        });
    }

    public async Task<Result<MenuDto>> CreateMenuAsync(MenuDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return Result<MenuDto>.Failure("Menu name is required.");

        var location = string.IsNullOrWhiteSpace(dto.Location) ? "Header" : dto.Location.Trim();
        var entity = new Menu
        {
            Name = dto.Name.Trim(),
            Location = location,
            IsActive = dto.IsActive
        };

        await _menus.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MenuDto>.Ok(new MenuDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Location = entity.Location,
            IsActive = entity.IsActive,
            Items = new List<MenuItemDto>()
        }, "Menu created.");
    }

    public async Task<Result<MenuDto>> UpdateMenuAsync(MenuDto dto, CancellationToken cancellationToken = default)
    {
        var menu = await _menus.GetByIdAsync(dto.Id, cancellationToken);
        if (menu is null || menu.IsDeleted)
            return Result<MenuDto>.Failure("Menu not found.");

        if (string.IsNullOrWhiteSpace(dto.Name))
            return Result<MenuDto>.Failure("Menu name is required.");

        menu.Name = dto.Name.Trim();
        menu.Location = string.IsNullOrWhiteSpace(dto.Location) ? menu.Location : dto.Location.Trim();
        menu.IsActive = dto.IsActive;
        menu.UpdatedAt = DateTime.UtcNow;
        _menus.Update(menu);

        var existing = (await _menuItems.FindAsync(i => i.MenuId == menu.Id && !i.IsDeleted, cancellationToken))
            .ToDictionary(i => i.Id);
        var keptIds = new HashSet<Guid>();

        var flatItems = FlattenMenuItems(dto.Items ?? new List<MenuItemDto>());
        var order = 0;
        foreach (var itemDto in flatItems)
        {
            var title = (itemDto.Title ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(itemDto.Url))
                continue;

            if (itemDto.Id != Guid.Empty && existing.TryGetValue(itemDto.Id, out var entity))
            {
                entity.Title = string.IsNullOrWhiteSpace(title) ? entity.Title : title;
                entity.Url = itemDto.Url?.Trim();
                entity.DisplayOrder = itemDto.DisplayOrder != 0 ? itemDto.DisplayOrder : order;
                entity.OpenInNewTab = itemDto.OpenInNewTab;
                entity.CssClass = itemDto.CssClass;
                entity.IconClass = itemDto.IconClass;
                entity.UpdatedAt = DateTime.UtcNow;
                _menuItems.Update(entity);
                keptIds.Add(entity.Id);
            }
            else
            {
                var created = new MenuItem
                {
                    MenuId = menu.Id,
                    Title = string.IsNullOrWhiteSpace(title) ? "Link" : title,
                    Url = itemDto.Url?.Trim(),
                    DisplayOrder = itemDto.DisplayOrder != 0 ? itemDto.DisplayOrder : order,
                    OpenInNewTab = itemDto.OpenInNewTab,
                    CssClass = itemDto.CssClass,
                    IconClass = itemDto.IconClass
                };
                await _menuItems.AddAsync(created, cancellationToken);
                keptIds.Add(created.Id);
            }

            order++;
        }

        foreach (var orphan in existing.Values.Where(e => !keptIds.Contains(e.Id)))
        {
            orphan.IsDeleted = true;
            orphan.UpdatedAt = DateTime.UtcNow;
            _menuItems.Update(orphan);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetMenuByIdAsync(menu.Id, cancellationToken);
    }

    public async Task<Result> UpdateMenuItemsAsync(IReadOnlyList<MenuItemDto> items, CancellationToken cancellationToken = default)
    {
        if (items is null || items.Count == 0)
            return Result.Failure("No menu items provided.");

        var existing = (await _menuItems.FindAsync(i => !i.IsDeleted, cancellationToken)).ToDictionary(i => i.Id);
        foreach (var dto in items)
        {
            if (!existing.TryGetValue(dto.Id, out var entity))
                continue;

            entity.Title = string.IsNullOrWhiteSpace(dto.Title) ? entity.Title : dto.Title.Trim();
            entity.Url = dto.Url;
            entity.DisplayOrder = dto.DisplayOrder;
            entity.OpenInNewTab = dto.OpenInNewTab;
            entity.CssClass = dto.CssClass;
            entity.IconClass = dto.IconClass;
            entity.UpdatedAt = DateTime.UtcNow;
            _menuItems.Update(entity);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok("Menu items updated.");
    }

    private static List<MenuItemDto> FlattenMenuItems(IEnumerable<MenuItemDto> items)
    {
        var flat = new List<MenuItemDto>();
        void Walk(IEnumerable<MenuItemDto> source)
        {
            foreach (var item in source)
            {
                flat.Add(item);
                if (item.Children is { Count: > 0 })
                    Walk(item.Children);
            }
        }
        Walk(items);
        return flat;
    }

    public async Task<Result<IReadOnlyList<ThemeSettingDto>>> GetThemeSettingsAsync(CancellationToken cancellationToken = default)
    {
        var items = (await _themeSettings.FindAsync(t => !t.IsDeleted, cancellationToken))
            .Select(t => new ThemeSettingDto { Id = t.Id, Key = t.Key, Value = t.Value, Group = t.Group })
            .ToList();
        return Result<IReadOnlyList<ThemeSettingDto>>.Ok(items);
    }

    public async Task<Result<IReadOnlyList<ThemeSettingDto>>> UpdateThemeSettingsAsync(
        IReadOnlyList<ThemeSettingDto> settings,
        CancellationToken cancellationToken = default)
    {
        if (settings is null || settings.Count == 0)
            return Result<IReadOnlyList<ThemeSettingDto>>.Failure("No theme settings provided.");

        var existing = (await _themeSettings.FindAsync(t => !t.IsDeleted, cancellationToken)).ToDictionary(t => t.Id);
        foreach (var dto in settings)
        {
            if (!existing.TryGetValue(dto.Id, out var entity))
                continue;

            entity.Value = dto.Value?.Trim() ?? string.Empty;
            entity.UpdatedAt = DateTime.UtcNow;
            _themeSettings.Update(entity);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetThemeSettingsAsync(cancellationToken);
    }

    public async Task<Result<IReadOnlyList<WebsiteSettingDto>>> GetWebsiteSettingsAsync(CancellationToken cancellationToken = default)
    {
        var items = (await _websiteSettings.FindAsync(w => !w.IsDeleted, cancellationToken))
            .Select(w => new WebsiteSettingDto
            {
                Id = w.Id,
                Key = w.Key,
                Value = w.Value,
                Group = w.Group,
                Description = w.Description
            }).ToList();
        return Result<IReadOnlyList<WebsiteSettingDto>>.Ok(items);
    }

    public async Task<Result<IReadOnlyList<WebsiteSettingDto>>> UpdateWebsiteSettingsAsync(
        IReadOnlyList<WebsiteSettingDto> settings,
        CancellationToken cancellationToken = default)
    {
        if (settings is null || settings.Count == 0)
            return Result<IReadOnlyList<WebsiteSettingDto>>.Failure("No website settings provided.");

        var existingById = (await _websiteSettings.FindAsync(w => !w.IsDeleted, cancellationToken)).ToDictionary(w => w.Id);
        var existingByKey = existingById.Values.ToDictionary(w => w.Key, StringComparer.OrdinalIgnoreCase);

        foreach (var dto in settings)
        {
            if (dto.Id != Guid.Empty && existingById.TryGetValue(dto.Id, out var byId))
            {
                byId.Value = dto.Value?.Trim() ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(dto.Group))
                    byId.Group = dto.Group;
                if (dto.Description is not null)
                    byId.Description = dto.Description;
                byId.UpdatedAt = DateTime.UtcNow;
                _websiteSettings.Update(byId);
                continue;
            }

            if (!string.IsNullOrWhiteSpace(dto.Key) && existingByKey.TryGetValue(dto.Key, out var byKey))
            {
                byKey.Value = dto.Value?.Trim() ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(dto.Group))
                    byKey.Group = dto.Group;
                byKey.UpdatedAt = DateTime.UtcNow;
                _websiteSettings.Update(byKey);
                continue;
            }

            if (string.IsNullOrWhiteSpace(dto.Key))
                continue;

            var entity = new WebsiteSetting
            {
                Key = dto.Key.Trim(),
                Value = dto.Value?.Trim() ?? string.Empty,
                Group = dto.Group ?? "General",
                Description = dto.Description
            };
            await _websiteSettings.AddAsync(entity, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetWebsiteSettingsAsync(cancellationToken);
    }

    public async Task<Result<WebsiteSettingDto>> CreateWebsiteSettingAsync(WebsiteSettingDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Key))
            return Result<WebsiteSettingDto>.Failure("Setting key is required.");

        var key = dto.Key.Trim();
        if (await _websiteSettings.ExistsAsync(w => w.Key == key && !w.IsDeleted, cancellationToken))
            return Result<WebsiteSettingDto>.Failure("A setting with this key already exists.");

        var entity = new WebsiteSetting
        {
            Key = key,
            Value = dto.Value?.Trim() ?? string.Empty,
            Group = string.IsNullOrWhiteSpace(dto.Group) ? "General" : dto.Group.Trim(),
            Description = dto.Description
        };
        await _websiteSettings.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<WebsiteSettingDto>.Ok(new WebsiteSettingDto
        {
            Id = entity.Id,
            Key = entity.Key,
            Value = entity.Value,
            Group = entity.Group,
            Description = entity.Description
        }, "Setting created.");
    }

    public async Task<Result> DeleteWebsiteSettingAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _websiteSettings.GetByIdAsync(id, cancellationToken);
        if (entity is null || entity.IsDeleted)
            return Result.Failure("Setting not found.");

        entity.IsDeleted = true;
        entity.UpdatedAt = DateTime.UtcNow;
        _websiteSettings.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok("Setting deleted.");
    }

    public async Task<Result<HomePageLayoutConfig>> GetHomePageLayoutAsync(CancellationToken cancellationToken = default)
    {
        var existing = (await _websiteSettings.FindAsync(
                w => w.Key == HomePageLayoutConfig.SettingKey && !w.IsDeleted, cancellationToken))
            .FirstOrDefault();
        return Result<HomePageLayoutConfig>.Ok(HomePageLayoutConfig.Deserialize(existing?.Value));
    }

    public async Task<Result<HomePageLayoutConfig>> SaveHomePageLayoutAsync(
        HomePageLayoutConfig config,
        CancellationToken cancellationToken = default)
    {
        config = HomePageLayoutConfig.Normalize(config ?? HomePageLayoutConfig.CreateDefault());
        var json = HomePageLayoutConfig.Serialize(config);

        var existing = (await _websiteSettings.FindAsync(
                w => w.Key == HomePageLayoutConfig.SettingKey && !w.IsDeleted, cancellationToken))
            .FirstOrDefault();

        if (existing is null)
        {
            await _websiteSettings.AddAsync(new WebsiteSetting
            {
                Key = HomePageLayoutConfig.SettingKey,
                Value = json,
                Group = HomePageLayoutConfig.SettingGroup,
                Description = "JSON homepage layout: sections, order, visibility, product counts, sliders, spacing"
            }, cancellationToken);
        }
        else
        {
            existing.Value = json;
            existing.Group = HomePageLayoutConfig.SettingGroup;
            existing.UpdatedAt = DateTime.UtcNow;
            _websiteSettings.Update(existing);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<HomePageLayoutConfig>.Ok(config, "Homepage layout saved.");
    }

    private static List<MenuItemDto> BuildMenuTree(List<MenuItem> items)
    {
        var lookup = items.ToDictionary(i => i.Id, i => new MenuItemDto
        {
            Id = i.Id,
            MenuId = i.MenuId,
            Title = i.Title,
            Url = i.Url,
            DisplayOrder = i.DisplayOrder,
            OpenInNewTab = i.OpenInNewTab,
            CssClass = i.CssClass,
            IconClass = i.IconClass
        });

        var roots = new List<MenuItemDto>();
        foreach (var item in items.OrderBy(i => i.DisplayOrder))
        {
            var dto = lookup[item.Id];
            if (item.ParentMenuItemId is Guid parentId && lookup.TryGetValue(parentId, out var parent))
                parent.Children.Add(dto);
            else
                roots.Add(dto);
        }
        return roots;
    }

    private static BannerDto ToBannerDto(Banner b) =>
        new()
        {
            Id = b.Id,
            Title = b.Title,
            Subtitle = b.Subtitle,
            ImageUrl = b.ImageUrl,
            MobileImageUrl = b.MobileImageUrl,
            VideoUrl = b.VideoUrl,
            LinkUrl = b.LinkUrl,
            LinkText = b.LinkText,
            Type = b.Type,
            DisplayOrder = b.DisplayOrder,
            IsActive = b.IsActive
        };

    private static CmsPageDto ToPageDto(CmsPage page) =>
        new()
        {
            Id = page.Id,
            Title = page.Title,
            Slug = page.Slug,
            Content = page.Content,
            MetaTitle = page.MetaTitle,
            MetaDescription = page.MetaDescription,
            IsPublished = page.IsPublished,
            PublishedAt = page.PublishedAt,
            Template = page.Template
        };
}
