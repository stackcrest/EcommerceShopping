# LuxeWear

Premium fashion eCommerce platform — ASP.NET Core storefront (MVC), JWT REST API, and SQL Server backend.

## Tech stack

| Layer | Technology |
| --- | --- |
| Runtime | **.NET 8 / ASP.NET Core 8** (`net8.0`) |
| UI | Razor MVC, SignalR chat |
| API | Versioned REST (`/api/v1`), Swagger, JWT Bearer |
| Data | EF Core 8 + SQL Server (LocalDB for local dev) |
| Auth | ASP.NET Core Identity + JWT |
| Tests | xUnit, Moq, FluentAssertions, WebApplicationFactory |
| Docs / Ops | Docker Compose, architecture notes under `docs/` |

> **Note:** The solution targets **.NET 8** because SDK 9 was not available on the build machine. Upgrade path: install .NET 9 SDK, bump `TargetFramework` to `net9.0` in all projects / `Directory.Build.props`, update package versions, then re-test.

## Solution structure

```
LuxeWear.sln
├── src/
│   ├── LuxeWear.Domain          # Entities, enums, repository contracts
│   ├── LuxeWear.Application     # Services, DTOs, validators, mappings
│   ├── LuxeWear.Infrastructure  # EF Core, Identity, email/PDF, seeding
│   ├── LuxeWear.Web             # Customer storefront + Admin / SuperAdmin areas
│   └── LuxeWear.Api             # Mobile/headless REST API
├── tests/
│   ├── LuxeWear.Tests.Unit
│   └── LuxeWear.Tests.Integration
├── docs/
├── Dockerfile                   # Web image
├── Dockerfile.api               # API image
└── docker-compose.yml           # sqlserver + web + api
```

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server LocalDB **or** full SQL Server
- (Optional) Docker Desktop for containerized runs
- (Optional) `dotnet-ef` global tool for migrations

```bash
dotnet tool install -g dotnet-ef --version 8.0.11
```

## Getting started

### 1. Connection string

Edit `src/LuxeWear.Web/appsettings.json` and `src/LuxeWear.Api/appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=LuxeWearDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
}
```

### 2. Database

On first run, `DbSeeder` applies EF migrations when present, otherwise `EnsureCreated`, then seeds catalog/users.

To create / update migrations manually:

```bash
cd "D:\Ecommerce Management"
dotnet ef migrations add InitialCreate --project src/LuxeWear.Infrastructure --startup-project src/LuxeWear.Web --output-dir Data/Migrations
dotnet ef database update --project src/LuxeWear.Infrastructure --startup-project src/LuxeWear.Web
```

### 3. Run

```bash
dotnet restore LuxeWear.sln
dotnet build LuxeWear.sln

# Storefront (default https://localhost:7xxx — see launchSettings)
dotnet run --project src/LuxeWear.Web

# API + Swagger
dotnet run --project src/LuxeWear.Api
# Swagger UI (Development): https://localhost:<port>/swagger
```

### 4. Tests

```bash
dotnet test LuxeWear.sln
```

## Demo accounts

| Role | Email | Password |
| --- | --- | --- |
| Super Admin | `superadmin@luxewear.com` | `Admin@12345!` |
| Admin | `admin@luxewear.com` | `Admin@12345!` |
| Customer | `demo@luxewear.com` | `Customer@123!` |

Admin UI: `/Admin` · Super Admin: `/SuperAdmin`

## Features

- Catalog: products, variants, brands, categories, collections, search/filter
- Cart, wishlist, coupons, gift wrap, tax & free-shipping threshold
- Checkout & order lifecycle with status transitions
- Reviews, blog, CMS pages, banners, menus, theme tokens
- Invoices (PDF/QR), commissions, inventory low-stock
- JWT auth API for mobile clients, SignalR chat hubs
- Admin product/order management; SuperAdmin CMS & theme colors

## Project map

| Concern | Location |
| --- | --- |
| Domain entities | `src/LuxeWear.Domain/Entities` |
| Application services | `src/LuxeWear.Application/Services` |
| Cart totals / order transitions | `src/LuxeWear.Application/Common` |
| EF DbContext & seed | `src/LuxeWear.Infrastructure/Data` |
| Storefront controllers/views | `src/LuxeWear.Web` |
| REST controllers | `src/LuxeWear.Api/Controllers/v1` |
| Unit tests | `tests/LuxeWear.Tests.Unit` |
| Integration tests | `tests/LuxeWear.Tests.Integration` |

## Documentation

- [Architecture](docs/ARCHITECTURE.md)
- [API summary](docs/API.md)
- [Database](docs/DATABASE.md)
- [Deployment](docs/DEPLOYMENT.md)

## License

Proprietary — internal / educational use unless otherwise licensed.
