using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Domain.Constants;
using LuxeWear.Domain.Entities.Blog;
using LuxeWear.Domain.Entities.Catalog;
using LuxeWear.Domain.Entities.Cms;
using LuxeWear.Domain.Entities.Finance;
using LuxeWear.Domain.Entities.Marketing;
using LuxeWear.Domain.Enums;
using LuxeWear.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LuxeWear.Infrastructure.Data.Seed;

public class DbSeeder
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly ILogger<DbSeeder> _logger;

    public DbSeeder(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        ILogger<DbSeeder> logger)
    {
        _db = db;
        _userManager = userManager;
        _roleManager = roleManager;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        // Relational providers use EF migrations when present; InMemory uses EnsureCreated.
        if (_db.Database.IsRelational())
        {
            if (_db.Database.GetMigrations().Any())
                await _db.Database.MigrateAsync(cancellationToken);
            else
                await _db.Database.EnsureCreatedAsync(cancellationToken);
        }
        else
        {
            await _db.Database.EnsureCreatedAsync(cancellationToken);
        }

        // Always ensure identity baseline exists (roles/users), even if catalog was seeded earlier.
        await SeedRolesAsync();
        await SeedUsersAsync();
        await SeedDefaultMenuAccessAsync();
        await SeedSeoSettingsAsync(cancellationToken);
        await SeedWhatsAppSettingsAsync(cancellationToken);
        await SeedBrandingSettingsAsync(cancellationToken);

        if (await _db.Products.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Catalog already seeded.");
            return;
        }

        var categories = await SeedCategoriesAsync(cancellationToken);
        var brands = await SeedBrandsAsync(cancellationToken);
        await SeedProductsAsync(categories, brands, cancellationToken);
        await SeedCouponsAsync(cancellationToken);
        await SeedCmsAsync(cancellationToken);
        await SeedBlogAsync(cancellationToken);
        await SeedCommissionAsync(cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("LuxeWear database seeded successfully.");
    }

    private async Task SeedRolesAsync()
    {
        var roles = new (string Name, string Description)[]
        {
            (Roles.SuperAdmin, "Full platform control"),
            (Roles.Admin, "Store administration"),
            (Roles.Customer, "Storefront customer"),
            (Roles.Support, "Customer support agent")
        };

        foreach (var (name, description) in roles)
        {
            if (await _roleManager.RoleExistsAsync(name))
                continue;

            await _roleManager.CreateAsync(new ApplicationRole(name) { Description = description });
        }
    }

    private async Task SeedUsersAsync()
    {
        await EnsureUserAsync("superadmin@luxewear.com", "Admin@12345!", "Super", "Admin", Roles.SuperAdmin, "Super Admin");
        await EnsureUserAsync("admin@luxewear.com", "Admin@12345!", "Store", "Admin", Roles.Admin, "Admin");
        await EnsureUserAsync("demo@luxewear.com", "Customer@123!", "Demo", "Customer", Roles.Customer, "Demo Customer");
    }

    private async Task SeedDefaultMenuAccessAsync()
    {
        var adminRole = await _roleManager.FindByNameAsync(Roles.Admin);
        if (adminRole is null) return;

        var claims = await _roleManager.GetClaimsAsync(adminRole);
        if (claims.Any(c => c.Type == AdminMenuSections.ClaimType))
            return;

        foreach (var section in AdminMenuSections.All.Where(s => s.Area == "Admin"))
        {
            await _roleManager.AddClaimAsync(adminRole,
                new System.Security.Claims.Claim(AdminMenuSections.ClaimType, $"{section.Key}:RW"));
        }

        _logger.LogInformation("Default Admin menu access claims seeded.");
    }

    private async Task SeedSeoSettingsAsync(CancellationToken cancellationToken)
    {
        var existing = await _db.WebsiteSettings
            .Where(w => !w.IsDeleted && (w.Group == SeoSettingsDto.GroupName || w.Key.StartsWith("Seo")))
            .Select(w => w.Key)
            .ToListAsync(cancellationToken);

        var existingKeys = existing.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var added = 0;
        foreach (var (key, value, description) in SeoSettingsDto.Definitions)
        {
            if (existingKeys.Contains(key))
                continue;

            _db.WebsiteSettings.Add(new WebsiteSetting
            {
                Key = key,
                Value = value,
                Group = SeoSettingsDto.GroupName,
                Description = description
            });
            added++;
        }

        if (added > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded {Count} SEO website settings.", added);
        }
    }

    private async Task SeedBrandingSettingsAsync(CancellationToken cancellationToken)
    {
        var existing = await _db.WebsiteSettings
            .Where(w => !w.IsDeleted && (w.Group == BrandingSettingsDto.GroupName || w.Key.StartsWith("Branding")))
            .Select(w => w.Key)
            .ToListAsync(cancellationToken);

        var existingKeys = existing.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var defaults = new BrandingSettingsDto
        {
            StoreName = "वस्त्रvilla",
            Tagline = "Fashion that flows with you",
            LogoUrl = "/branding/defaults/vastravilla-logo-primary.svg",
            LogoDarkUrl = "/branding/defaults/vastravilla-logo-primary.svg",
            SymbolUrl = "/branding/defaults/vastravilla-symbol.svg",
            FaviconUrl = "/branding/defaults/vastravilla-favicon.svg",
            AppleTouchIconUrl = "/branding/defaults/vastravilla-logo-stacked.svg",
            HeaderDisplay = "both",
            LogoHeight = 36,
            ThemeColor = "#0A0A0A",
            BackgroundColor = "#F5F0E8",
            LogoColor = "#0A0A0A",
            BrandNameColor = "#0A0A0A",
            ApplyLogoTint = true
        };

        var added = 0;
        foreach (var setting in defaults.ToSettings())
        {
            if (existingKeys.Contains(setting.Key))
                continue;

            _db.WebsiteSettings.Add(new WebsiteSetting
            {
                Key = setting.Key,
                Value = setting.Value,
                Group = BrandingSettingsDto.GroupName,
                Description = setting.Description
            });
            added++;
        }

        if (added > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded {Count} branding website settings.", added);
        }
    }

    private async Task SeedWhatsAppSettingsAsync(CancellationToken cancellationToken)
    {
        var existing = await _db.WebsiteSettings
            .Where(w => !w.IsDeleted && (w.Group == WhatsAppSettingsDto.GroupName || w.Key.StartsWith("WhatsApp")))
            .Select(w => w.Key)
            .ToListAsync(cancellationToken);

        var existingKeys = existing.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var added = 0;
        foreach (var (key, value, description) in WhatsAppSettingsDto.Definitions)
        {
            if (existingKeys.Contains(key))
                continue;

            _db.WebsiteSettings.Add(new WebsiteSetting
            {
                Key = key,
                Value = value,
                Group = WhatsAppSettingsDto.GroupName,
                Description = description
            });
            added++;
        }

        if (added > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded {Count} WhatsApp website settings.", added);
        }
    }

    private async Task EnsureUserAsync(
        string email,
        string password,
        string firstName,
        string lastName,
        string role,
        string displayName)
    {
        var existing = await _userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (!await _userManager.IsInRoleAsync(existing, role))
                await _userManager.AddToRoleAsync(existing, role);
            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = firstName,
            LastName = lastName,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            LoyaltyLevel = LoyaltyLevel.Gold
        };

        var result = await _userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            _logger.LogError("Failed to create user {Email}: {Errors}",
                email, string.Join(", ", result.Errors.Select(e => e.Description)));
            return;
        }

        await _userManager.AddToRoleAsync(user, role);

        _db.UserProfiles.Add(new Domain.Entities.Identity.UserProfile
        {
            UserId = user.Id,
            FirstName = firstName,
            LastName = lastName,
            DisplayName = displayName,
            LoyaltyLevel = LoyaltyLevel.Gold,
            LoyaltyPoints = role == Roles.Customer ? 250 : 0,
            IsActive = true
        });
    }

    private async Task<Dictionary<string, Category>> SeedCategoriesAsync(CancellationToken cancellationToken)
    {
        var mens = Cat("Men's Clothing", "mens-clothing", "Tailored essentials for the modern gentleman", 1);
        var womens = Cat("Women's Clothing", "womens-clothing", "Elegant silhouettes and everyday luxury", 2);
        var kids = Cat("Kids", "kids", "Refined pieces for little ones", 3);
        var shoes = Cat("Shoes", "shoes", "Footwear crafted for presence", 4);
        var watches = Cat("Watches", "watches", "Timepieces with character", 5);
        var sunglasses = Cat("Sunglasses", "sunglasses", "Statement frames and UV protection", 6);
        var wallets = Cat("Wallets", "wallets", "Leather goods and cardholders", 7);
        var bags = Cat("Bags", "bags", "Handbags, totes and weekenders", 8);
        var jewellery = Cat("Jewellery", "jewellery", "Fine accents and everyday gold", 9);
        var accessories = Cat("Accessories", "accessories", "Belts, scarves and finishing touches", 10);
        var premium = Cat("Premium Collection", "premium-collection", "Limited luxury edits", 11, isFeatured: true);
        var arrivals = Cat("New Arrivals", "new-arrivals", "Just landed", 12, isFeatured: true);
        var trending = Cat("Trending", "trending", "What everyone is wearing", 13, isFeatured: true);

        _db.Categories.AddRange(mens, womens, kids, shoes, watches, sunglasses, wallets, bags, jewellery, accessories, premium, arrivals, trending);
        await _db.SaveChangesAsync(cancellationToken);

        var children = new[]
        {
            Cat("Men's Shirts", "mens-shirts", parent: mens.Id, order: 1),
            Cat("Men's Trousers", "mens-trousers", parent: mens.Id, order: 2),
            Cat("Women's Dresses", "womens-dresses", parent: womens.Id, order: 1),
            Cat("Women's Tops", "womens-tops", parent: womens.Id, order: 2),
            Cat("Sneakers", "sneakers", parent: shoes.Id, order: 1),
            Cat("Heels", "heels", parent: shoes.Id, order: 2),
            Cat("Tote Bags", "tote-bags", parent: bags.Id, order: 1)
        };

        _db.Categories.AddRange(children);
        await _db.SaveChangesAsync(cancellationToken);

        return new Dictionary<string, Category>(StringComparer.OrdinalIgnoreCase)
        {
            ["mens"] = mens,
            ["womens"] = womens,
            ["kids"] = kids,
            ["shoes"] = shoes,
            ["watches"] = watches,
            ["sunglasses"] = sunglasses,
            ["wallets"] = wallets,
            ["bags"] = bags,
            ["jewellery"] = jewellery,
            ["accessories"] = accessories,
            ["premium"] = premium,
            ["arrivals"] = arrivals,
            ["trending"] = trending,
            ["mens-shirts"] = children[0],
            ["womens-dresses"] = children[2],
            ["sneakers"] = children[4],
            ["tote-bags"] = children[6]
        };
    }

    private static Category Cat(
        string name,
        string slug,
        string? description = null,
        int order = 0,
        Guid? parent = null,
        bool isFeatured = false) => new()
    {
        Name = name,
        Slug = slug,
        Description = description,
        DisplayOrder = order,
        ParentCategoryId = parent,
        IsActive = true,
        IsFeatured = isFeatured,
        ImageUrl = "https://images.unsplash.com/photo-1445205170230-053b83016050?w=800"
    };

    private async Task<Dictionary<string, Brand>> SeedBrandsAsync(CancellationToken cancellationToken)
    {
        var brands = new[]
        {
            Brand("LuxeWear", "luxewear", "Our signature house line — quiet luxury for every season.", true, "https://images.unsplash.com/photo-1441986300917-64674bd600d8?w=800", "https://images.unsplash.com/photo-1469334031218-e382a71b716b?w=1200"),
            Brand("Aura", "aura", "Soft minimalism with luminous fabrics.", true, "https://images.unsplash.com/photo-1483985988355-763728e1935b?w=800", "https://images.unsplash.com/photo-1483985988355-763728e1935b?w=1200"),
            Brand("Volt", "volt", "Bold energy for street-ready silhouettes.", true, "https://images.unsplash.com/photo-1515886657613-9f3515b0c78f?w=800", "https://images.unsplash.com/photo-1515886657613-9f3515b0c78f?w=1200"),
            Brand("Maison Noir", "maison-noir", "Parisian eveningwear and tailored blacks.", true, "https://images.unsplash.com/photo-1490481651871-ab68de25d43d?w=800", "https://images.unsplash.com/photo-1490481651871-ab68de25d43d?w=1200"),
            Brand("Urban Thread", "urban-thread", "City staples with architectural cuts.", true, "https://images.unsplash.com/photo-1445205170230-053b83016050?w=800", "https://images.unsplash.com/photo-1445205170230-053b83016050?w=1200"),
            Brand("Solé", "sole", "Sun-washed linen and resort essentials."),
            Brand("Crystal & Co", "crystal-and-co", "Jewellery and watch collaborations.")
        };

        _db.Brands.AddRange(brands);
        await _db.SaveChangesAsync(cancellationToken);

        return brands.ToDictionary(b => b.Slug, b => b, StringComparer.OrdinalIgnoreCase);
    }

    private static Brand Brand(
        string name,
        string slug,
        string description,
        bool featured = false,
        string? logoUrl = null,
        string? bannerUrl = null) => new()
    {
        Name = name,
        Slug = slug,
        Description = description,
        IsActive = true,
        IsFeatured = featured,
        LogoUrl = logoUrl ?? "https://images.unsplash.com/photo-1441986300917-64674bd600d8?w=400",
        BannerUrl = bannerUrl ?? "https://images.unsplash.com/photo-1469334031218-e382a71b716b?w=1200"
    };

    private async Task SeedProductsAsync(
        Dictionary<string, Category> categories,
        Dictionary<string, Brand> brands,
        CancellationToken cancellationToken)
    {
        var products = new List<(Product Product, string[] Sizes, string[] Colors)>
        {
            Make("Silk Charmeuse Blouse", "silk-charmeuse-blouse", "LW-W-001", categories["womens"], brands["aura"], 189m, 149m,
                "https://images.unsplash.com/photo-1564257631407-4deb1f99d992?w=800", true, true),
            Make("Tailored Wool Blazer", "tailored-wool-blazer", "LW-M-002", categories["mens"], brands["maison-noir"], 420m, 360m,
                "https://images.unsplash.com/photo-1594938298603-c8148c4dae35?w=800", true),
            Make("Pleated Midi Dress", "pleated-midi-dress", "LW-W-003", categories["womens-dresses"], brands["luxewear"], 265m, null,
                "https://images.unsplash.com/photo-1595777457583-95e059d581b8?w=800", isNew: true),
            Make("Relaxed Linen Shirt", "relaxed-linen-shirt", "LW-M-004", categories["mens-shirts"], brands["sole"], 128m, 98m,
                "https://images.unsplash.com/photo-1596755094514-f87e34085b2c?w=800"),
            Make("Leather Crossbody", "leather-crossbody", "LW-B-005", categories["bags"], brands["urban-thread"], 310m, null,
                "https://images.unsplash.com/photo-1548036328-c9fa89d128fa?w=800", true),
            Make("Crystal Drop Earrings", "crystal-drop-earrings", "LW-J-006", categories["jewellery"], brands["crystal-and-co"], 95m, 75m,
                "https://images.unsplash.com/photo-1535632066927-ab7c9ab60908?w=800"),
            Make("Aviator Sunglasses", "aviator-sunglasses", "LW-S-007", categories["sunglasses"], brands["volt"], 180m, null,
                "https://images.unsplash.com/photo-1511499767150-a48a237f0083?w=800", isTrending: true),
            Make("Chronograph Watch", "chronograph-watch", "LW-W-008", categories["watches"], brands["crystal-and-co"], 540m, 480m,
                "https://images.unsplash.com/photo-1524592094714-0f0654e20314?w=800", true),
            Make("Suede Chelsea Boots", "suede-chelsea-boots", "LW-SH-009", categories["shoes"], brands["maison-noir"], 295m, null,
                "https://images.unsplash.com/photo-1638247025967-b4cc0c7c8f0a?w=800"),
            Make("Canvas Sneakers", "canvas-sneakers", "LW-SH-010", categories["sneakers"], brands["volt"], 110m, 89m,
                "https://images.unsplash.com/photo-1549298916-b41d501d3772?w=800", isTrending: true),
            Make("Structured Tote", "structured-tote", "LW-B-011", categories["tote-bags"], brands["luxewear"], 240m, null,
                "https://images.unsplash.com/photo-1590874103328-eac38a67437f?w=800", isNew: true),
            Make("Bifold Leather Wallet", "bifold-leather-wallet", "LW-WL-012", categories["wallets"], brands["urban-thread"], 85m, 68m,
                "https://images.unsplash.com/photo-1627123424574-724758594f93?w=800"),
            Make("Cashmere Scarf", "cashmere-scarf", "LW-A-013", categories["accessories"], brands["aura"], 160m, null,
                "https://images.unsplash.com/photo-1520903920243-00d872a2d1c9?w=800"),
            Make("Kids Soft Knit Set", "kids-soft-knit-set", "LW-K-014", categories["kids"], brands["sole"], 78m, 62m,
                "https://images.unsplash.com/photo-1519238263530-99bdd11df2ea?w=800"),
            Make("Satin Evening Gown", "satin-evening-gown", "LW-P-015", categories["premium"], brands["maison-noir"], 890m, 790m,
                "https://images.unsplash.com/photo-1566174053879-31528523f8ae?w=800", true, true),
            Make("Oversized Denim Jacket", "oversized-denim-jacket", "LW-T-016", categories["trending"], brands["volt"], 145m, 120m,
                "https://images.unsplash.com/photo-1576995853123-5a10305d93c0?w=800", isTrending: true),
            Make("Pearl Collar Necklace", "pearl-collar-necklace", "LW-J-017", categories["jewellery"], brands["crystal-and-co"], 210m, null,
                "https://images.unsplash.com/photo-1599643478518-a784e5dc4c8f?w=800", isNew: true),
            Make("Wide-Leg Trousers", "wide-leg-trousers", "LW-M-018", categories["mens"], brands["urban-thread"], 175m, 149m,
                "https://images.unsplash.com/photo-1473966968600-fa801b869a1a?w=800")
        };

        foreach (var (product, sizes, colors) in products)
        {
            _db.Products.Add(product);
            await _db.SaveChangesAsync(cancellationToken);

            var colorHex = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Black"] = "#1A1A1A",
                ["Ivory"] = "#F8F5F0",
                ["Gold"] = "#C9A96E",
                ["Burgundy"] = "#4A0E1C",
                ["Navy"] = "#1B2A41",
                ["Camel"] = "#C19A6B",
                ["White"] = "#FFFFFF",
                ["Olive"] = "#556B2F"
            };

            var variantIndex = 1;
            foreach (var size in sizes)
            {
                foreach (var color in colors)
                {
                    _db.ProductVariants.Add(new ProductVariant
                    {
                        ProductId = product.Id,
                        Sku = $"{product.Sku}-{size}-{color[..Math.Min(3, color.Length)].ToUpperInvariant()}-{variantIndex}",
                        Size = size,
                        Color = color,
                        ColorHex = colorHex.GetValueOrDefault(color),
                        StockQuantity = 25 - variantIndex,
                        IsActive = true
                    });
                    variantIndex++;
                }
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static (Product Product, string[] Sizes, string[] Colors) Make(
        string name,
        string slug,
        string sku,
        Category category,
        Brand brand,
        decimal price,
        decimal? sale,
        string imageUrl,
        bool featured = false,
        bool isNew = false,
        bool isTrending = false)
    {
        var product = new Product
        {
            Name = name,
            Slug = slug,
            Sku = sku,
            ShortDescription = $"{name} — crafted for the LuxeWear wardrobe.",
            Description = $"{name} combines refined materials with contemporary silhouette. Designed for lasting wear and effortless elegance.",
            BrandId = brand.Id,
            CategoryId = category.Id,
            BasePrice = price,
            SalePrice = sale,
            CostPrice = Math.Round(price * 0.45m, 2),
            DiscountPercentage = sale.HasValue ? Math.Round((price - sale.Value) / price * 100, 2) : 0,
            StockQuantity = 80,
            IsActive = true,
            IsFeatured = featured,
            IsNewArrival = isNew,
            IsTrending = isTrending,
            Material = "Premium blend",
            Gender = category.Slug.Contains("womens") ? "Women" : category.Slug.Contains("mens") ? "Men" : "Unisex",
            AverageRating = 4.6m,
            ReviewCount = 12,
            MetaTitle = $"{name} | LuxeWear",
            MetaDescription = $"Shop {name} at LuxeWear."
        };

        product.Images.Add(new ProductImage
        {
            ImageUrl = imageUrl,
            IsPrimary = true,
            DisplayOrder = 0,
            AltText = name
        });

        var apparel = category.Slug is "mens" or "womens" or "mens-shirts" or "womens-dresses" or "kids" or "premium" or "trending" or "arrivals";
        var sizes = apparel
            ? new[] { "S", "M", "L", "XL" }
            : category.Slug.Contains("shoe") || category.Slug == "sneakers"
                ? new[] { "7", "8", "9", "10" }
                : new[] { "One Size" };

        var colors = new[] { "Black", "Ivory", "Burgundy" };
        return (product, sizes, colors);
    }

    private async Task SeedCouponsAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        _db.Coupons.AddRange(
            new Coupon
            {
                Code = "WELCOME10",
                Description = "10% off your first order",
                Type = CouponType.Percentage,
                Value = 10,
                MinimumOrderAmount = 50,
                MaximumDiscount = 100,
                UsageLimit = 1000,
                PerUserLimit = 1,
                StartDate = now.AddDays(-1),
                EndDate = now.AddMonths(12),
                IsActive = true
            },
            new Coupon
            {
                Code = "FREESHIP",
                Description = "Free shipping on any order",
                Type = CouponType.FreeShipping,
                Value = 0,
                MinimumOrderAmount = 0,
                UsageLimit = 5000,
                PerUserLimit = 3,
                StartDate = now.AddDays(-1),
                EndDate = now.AddMonths(6),
                IsActive = true
            },
            new Coupon
            {
                Code = "FLASH20",
                Description = "Flash sale — 20% off",
                Type = CouponType.Percentage,
                Value = 20,
                MinimumOrderAmount = 100,
                MaximumDiscount = 200,
                UsageLimit = 200,
                PerUserLimit = 1,
                StartDate = now.AddDays(-1),
                EndDate = now.AddDays(14),
                IsActive = true
            });

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedCmsAsync(CancellationToken cancellationToken)
    {
        _db.ThemeSettings.AddRange(
            new ThemeSetting { Key = "PrimaryColor", Value = "#1A1A1A", Group = "Colors" },
            new ThemeSetting { Key = "BackgroundColor", Value = "#F8F5F0", Group = "Colors" },
            new ThemeSetting { Key = "AccentColor", Value = "#C9A96E", Group = "Colors" },
            new ThemeSetting { Key = "SecondaryColor", Value = "#4A0E1C", Group = "Colors" },
            new ThemeSetting { Key = "FontHeading", Value = "Cormorant Garamond", Group = "Typography" },
            new ThemeSetting { Key = "FontBody", Value = "DM Sans", Group = "Typography" });

        _db.WebsiteSettings.AddRange(
            new WebsiteSetting { Key = "StoreName", Value = "LuxeWear", Group = "General", Description = "Brand name" },
            new WebsiteSetting { Key = "SupportEmail", Value = "support@luxewear.com", Group = "General" },
            new WebsiteSetting { Key = "Currency", Value = "INR", Group = "Commerce" },
            new WebsiteSetting { Key = "TaxRate", Value = "18", Group = "Commerce" },
            new WebsiteSetting { Key = "FreeShippingThreshold", Value = "999", Group = "Shipping", Description = "Orders above this amount ship free" },
            new WebsiteSetting { Key = "ShippingFee", Value = "99", Group = "Shipping", Description = "Default shipping fee" },
            new WebsiteSetting { Key = "ShippingProvider", Value = "Standard Courier", Group = "Shipping" },
            new WebsiteSetting { Key = "CodEnabled", Value = "true", Group = "Payment", Description = "Enable cash on delivery" },
            new WebsiteSetting { Key = "RazorpayEnabled", Value = "false", Group = "Payment" },
            new WebsiteSetting { Key = "StripeEnabled", Value = "false", Group = "Payment" },
            new WebsiteSetting { Key = "SmtpHost", Value = "", Group = "Email" },
            new WebsiteSetting { Key = "SmtpPort", Value = "587", Group = "Email" },
            new WebsiteSetting { Key = "SmtpFrom", Value = "noreply@luxewear.com", Group = "Email" },
            new WebsiteSetting { Key = "MaintenanceMode", Value = "false", Group = "System", Description = "Toggle storefront maintenance mode" },
            new WebsiteSetting { Key = "AnnouncementText", Value = "Complimentary shipping on orders over ₹999 · Use code WELCOME10", Group = "Announcements" },
            new WebsiteSetting { Key = "AnnouncementEnabled", Value = "true", Group = "Announcements" },
            new WebsiteSetting { Key = "Tagline", Value = "Wear the extraordinary", Group = "General" },
            new WebsiteSetting { Key = "HomeSeasonalEditsTitle", Value = "Seasonal edits", Group = "Homepage", Description = "Homepage section title for featured collections" },
            new WebsiteSetting { Key = "HomeBrandsTitle", Value = "Brands we carry", Group = "Homepage", Description = "Homepage brands section title" },
            new WebsiteSetting { Key = "HomeNewArrivalsTitle", Value = "New arrivals", Group = "Homepage", Description = "Homepage new arrivals section title" },
            new WebsiteSetting
            {
                Key = HomePageLayoutConfig.SettingKey,
                Value = HomePageLayoutConfig.Serialize(HomePageLayoutConfig.CreateDefault()),
                Group = HomePageLayoutConfig.SettingGroup,
                Description = "JSON homepage layout: sections, order, visibility, product counts, sliders, spacing"
            });

        await SeedSeoSettingsAsync(cancellationToken);

        var newArrivalsCollection = new Collection
        {
            Name = "New Arrivals",
            Slug = "new-arrivals",
            Description = "Just landed pieces for the season",
            ImageUrl = "https://images.unsplash.com/photo-1469334031218-e382a71b716b?w=1200",
            BannerUrl = "https://images.unsplash.com/photo-1469334031218-e382a71b716b?w=1600",
            IsActive = true,
            IsFeatured = true
        };
        var premiumCollection = new Collection
        {
            Name = "Premium Collection",
            Slug = "premium-collection",
            Description = "Limited luxury edits",
            ImageUrl = "https://images.unsplash.com/photo-1490481651871-ab68de25d43d?w=1200",
            BannerUrl = "https://images.unsplash.com/photo-1490481651871-ab68de25d43d?w=1600",
            IsActive = true,
            IsFeatured = true
        };
        _db.Collections.AddRange(newArrivalsCollection, premiumCollection);

        _db.Banners.AddRange(
            new Banner
            {
                Title = "Autumn Atelier",
                Subtitle = "New season essentials in charcoal and gold",
                ImageUrl = "https://images.unsplash.com/photo-1469334031218-e382a71b716b?w=1600",
                LinkUrl = "/collections/new-arrivals",
                LinkText = "Shop New Arrivals",
                Type = BannerType.Hero,
                DisplayOrder = 1,
                IsActive = true
            },
            new Banner
            {
                Title = "Premium Edit",
                Subtitle = "Limited pieces from Maison Noir",
                ImageUrl = "https://images.unsplash.com/photo-1490481651871-ab68de25d43d?w=1600",
                LinkUrl = "/collections/premium-collection",
                LinkText = "Explore Premium",
                Type = BannerType.Promotional,
                DisplayOrder = 2,
                IsActive = true
            });

        var header = new Menu { Name = "Main Header", Location = "Header", IsActive = true };
        _db.Menus.Add(header);
        await _db.SaveChangesAsync(cancellationToken);

        _db.MenuItems.AddRange(
            new MenuItem { MenuId = header.Id, Title = "Women", Url = "/c/womens-clothing", DisplayOrder = 1 },
            new MenuItem { MenuId = header.Id, Title = "Men", Url = "/c/mens-clothing", DisplayOrder = 2 },
            new MenuItem { MenuId = header.Id, Title = "New Arrivals", Url = "/collections/new-arrivals", DisplayOrder = 3 },
            new MenuItem { MenuId = header.Id, Title = "Premium", Url = "/collections/premium-collection", DisplayOrder = 4 },
            new MenuItem { MenuId = header.Id, Title = "Journal", Url = "/blog", DisplayOrder = 5 });

        var newArrivalProducts = await _db.Products.Where(p => p.IsNewArrival && !p.IsDeleted).ToListAsync(cancellationToken);
        foreach (var product in newArrivalProducts)
            product.CollectionId = newArrivalsCollection.Id;

        var premiumCategory = await _db.Categories.FirstOrDefaultAsync(c => c.Slug == "premium-collection", cancellationToken);
        if (premiumCategory is not null)
        {
            var premiumProducts = await _db.Products.Where(p => p.CategoryId == premiumCategory.Id && !p.IsDeleted).ToListAsync(cancellationToken);
            foreach (var product in premiumProducts)
                product.CollectionId = premiumCollection.Id;
        }

        var now = DateTime.UtcNow;
        _db.CmsPages.AddRange(
            Page("About Us", "about", "<p>LuxeWear is a fashion house dedicated to quiet luxury, timeless cuts, and responsible craftsmanship.</p>", now),
            Page("Privacy Policy", "privacy", "<p>We respect your privacy and protect your personal data in accordance with applicable law.</p>", now),
            Page("Terms & Conditions", "terms", "<p>By using LuxeWear you agree to our terms of sale, returns, and acceptable use.</p>", now),
            Page("Shipping Information", "shipping", "<p>Orders over the free-shipping threshold ship complimentary. Standard delivery is 3–7 business days.</p>", now),
            Page("Returns & Exchanges", "returns", "<p>Unworn items may be returned within 14 days with original tags attached.</p>", now));

        _db.SocialMediaSettings.AddRange(
            new SocialMediaSetting { Platform = "Instagram", Url = "https://instagram.com/luxewear", IconClass = "instagram", DisplayOrder = 1 },
            new SocialMediaSetting { Platform = "Pinterest", Url = "https://pinterest.com/luxewear", IconClass = "pinterest", DisplayOrder = 2 },
            new SocialMediaSetting { Platform = "Facebook", Url = "https://facebook.com/luxewear", IconClass = "facebook", DisplayOrder = 3 });

        _db.Announcements.Add(new Announcement
        {
            Message = "Complimentary shipping on orders over ₹999 · Use code WELCOME10 for 10% off",
            IsActive = true,
            BackgroundColor = "#1A1A1A",
            TextColor = "#F8F5F0",
            StartDate = now.AddDays(-1),
            EndDate = now.AddMonths(1)
        });

        _db.Faqs.AddRange(
            new Faq { Question = "How long does shipping take?", Answer = "Standard delivery is 3–7 business days.", DisplayOrder = 1 },
            new Faq { Question = "Do you offer international shipping?", Answer = "Yes, selected destinations are supported at checkout.", DisplayOrder = 2 });

        _db.Testimonials.Add(new Testimonial
        {
            CustomerName = "Aisha R.",
            Content = "The silk blouse feels extraordinary — packaging and fit were flawless.",
            Rating = 5,
            IsApproved = true,
            DisplayOrder = 1
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static CmsPage Page(string title, string slug, string content, DateTime publishedAt) => new()
    {
        Title = title,
        Slug = slug,
        Content = content,
        IsPublished = true,
        PublishedAt = publishedAt,
        MetaTitle = $"{title} | LuxeWear",
        MetaDescription = title
    };

    private async Task SeedBlogAsync(CancellationToken cancellationToken)
    {
        var fashion = new BlogCategory { Name = "Fashion", Slug = "fashion", Description = "Style stories" };
        var lifestyle = new BlogCategory { Name = "Lifestyle", Slug = "lifestyle", Description = "Living well" };
        _db.BlogCategories.AddRange(fashion, lifestyle);
        await _db.SaveChangesAsync(cancellationToken);

        var now = DateTime.UtcNow;
        _db.BlogPosts.AddRange(
            new BlogPost
            {
                Title = "The Quiet Luxury Edit",
                Slug = "quiet-luxury-edit",
                Excerpt = "How to build a capsule wardrobe with charcoal, ivory, and gold accents.",
                Content = "<p>Quiet luxury is about texture, proportion, and restraint. Start with a tailored blazer, a silk blouse, and polished leather goods.</p>",
                FeaturedImageUrl = "https://images.unsplash.com/photo-1483985988355-763728e1935b?w=1200",
                AuthorName = "LuxeWear Editorial",
                CategoryId = fashion.Id,
                IsPublished = true,
                PublishedAt = now.AddDays(-3),
                AllowComments = true
            },
            new BlogPost
            {
                Title = "Resort Layers with Solé",
                Slug = "resort-layers-sole",
                Excerpt = "Linen, light, and sun-washed tones for the season ahead.",
                Content = "<p>Solé's resort collection celebrates breathable fabrics and effortless drape — perfect for travel and warm evenings.</p>",
                FeaturedImageUrl = "https://images.unsplash.com/photo-1469334031218-e382a71b716b?w=1200",
                AuthorName = "LuxeWear Editorial",
                CategoryId = lifestyle.Id,
                IsPublished = true,
                PublishedAt = now.AddDays(-1),
                AllowComments = true
            });

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedCommissionAsync(CancellationToken cancellationToken)
    {
        _db.CommissionRules.Add(new CommissionRule
        {
            Name = "Default Platform Commission",
            Type = CommissionType.Promotional,
            Percentage = 10,
            StartDate = DateTime.UtcNow.AddYears(-1),
            IsActive = true,
            Priority = 1
        });

        _db.Warehouses.Add(new Warehouse
        {
            Name = "Main Distribution Centre",
            Code = "MDC-01",
            Address = "LuxeWear Logistics Park, Mumbai",
            IsActive = true
        });

        await _db.SaveChangesAsync(cancellationToken);
    }
}
