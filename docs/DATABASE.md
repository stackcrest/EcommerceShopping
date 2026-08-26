# LuxeWear database

## Provider

- **Production / Docker:** Microsoft SQL Server
- **Local default:** SQL Server LocalDB (`(localdb)\mssqllocaldb`)
- **Integration tests:** EF Core InMemory (factory replaces `ApplicationDbContext`)

Connection key: `ConnectionStrings:DefaultConnection`

## Schema overview

Major `DbSet` groups on `ApplicationDbContext`:

| Area | Tables (entities) |
| --- | --- |
| Identity | AspNetUsers/Roles (+ `UserProfile`, addresses) |
| Catalog | Products, Variants, Images, Brands, Categories, Collections, Reviews |
| Shopping | ShoppingCarts, CartItems, Wishlists |
| Orders | Orders, OrderItems, StatusHistory, Payments, Shipments, Returns, Refunds |
| Finance | Invoices, CommissionRules, CommissionTransactions |
| Marketing | Coupons, CouponUsages, Promotions |
| CMS | CmsPages, Banners, Menus, MenuItems, Faqs, Testimonials, ThemeSettings, WebsiteSettings |
| Blog | BlogPosts |
| Support | Notifications, Chat rooms/messages |
| Logging | optional Serilog `SerilogLogs` (sink) |

Indexes of note: unique coupon codes, product SKUs/slugs (see EF configurations under `Infrastructure/Data/Configurations`).

## Migrations

```bash
dotnet ef migrations add <Name> --project src/LuxeWear.Infrastructure --startup-project src/LuxeWear.Web --output-dir Data/Migrations
dotnet ef database update --project src/LuxeWear.Infrastructure --startup-project src/LuxeWear.Web
```

Design-time creation uses `ApplicationDbContextFactory` (does not require the Web host to open SQL at design time). Apply migrations against a reachable SQL Server / LocalDB instance.

### Startup behavior (`DbSeeder`)

1. If the provider is **relational** and migration classes exist → `MigrateAsync()`
2. Else (InMemory / no migrations) → `EnsureCreatedAsync()`
3. Seed roles, users, categories, brands, products, coupons, CMS, blog, commission rule when catalog is empty

Initial migration: `src/LuxeWear.Infrastructure/Data/Migrations/InitialCreate` (generated via design-time factory). Prefer `dotnet-ef` **8.0.x** to match `net8.0` if tool version mismatches occur.

## Seed users / passwords

| Email | Password | Role |
| --- | --- | --- |
| `superadmin@luxewear.com` | `Admin@12345!` | SuperAdmin |
| `admin@luxewear.com` | `Admin@12345!` | Admin |
| `demo@luxewear.com` | `Customer@123!` | Customer |

Sample coupons (when seeded): percentage / free-shipping codes — see `DbSeeder.SeedCouponsAsync`.

Theme color keys: `PrimaryColor`, `BackgroundColor`, `AccentColor`, `SecondaryColor` (+ typography fonts).
