# LuxeWear architecture

## Overview

LuxeWear follows **Clean Architecture** with dependency inversion toward the Domain:

```
LuxeWear.Web  ─┐
LuxeWear.Api  ─┼──► Application ──► Domain
               │         ▲
               └─────────┴── Infrastructure (EF, Identity, email, files)
```

- **Domain** — entities, enums, `IRepository` / `IUnitOfWork` contracts. No framework dependencies.
- **Application** — use cases (services), DTOs, FluentValidation validators, mappers, pure helpers (`CartTotalsCalculator`, `OrderStatusTransitions`).
- **Infrastructure** — `ApplicationDbContext`, Identity, JWT tokens, repositories, Serilog, PDF/email, `DbSeeder`.
- **Web** — Razor MVC storefront, Areas `Admin` / `SuperAdmin`, cookie/Identity UI, SignalR.
- **Api** — versioned JWT REST API for mobile/SPA clients, Swagger, rate limiting.

## Key flows

### Catalog & cart

Controllers → `IProductService` / `ICartService` → repositories → SQL Server.  
Totals use `CartTotalsCalculator` with `StoreSettings` (tax %, shipping fee, free-shipping threshold, gift-wrap fee).

### Orders

`IOrderService` places orders from cart, records coupon usage, calculates commission via `ICommissionService`, and enforces `OrderStatusTransitions` (admin override available in Admin area).

### Auth

- **Web:** cookie Identity (same `ApplicationUser` store).
- **Api:** JWT access + refresh tokens via `IAuthService` / `ITokenService`.

## Cross-cutting

| Concern | Approach |
| --- | --- |
| Results | `Result` / `Result<T>` → `ApiResponse` in API |
| Validation | FluentValidation on DTOs |
| Logging | Serilog (console; optional SQL sink outside Testing) |
| Realtime | SignalR hubs under `/hubs/chat` |
| Config | `ConnectionStrings`, `Jwt`, `App:*`, `Cors`, `IpRateLimiting` |

## Testing strategy

- **Unit:** Application pure logic and services with Moq'd `IRepository` / `IUnitOfWork`.
- **Integration:** `WebApplicationFactory` against Api with EF **InMemory** replacing SQL Server.
