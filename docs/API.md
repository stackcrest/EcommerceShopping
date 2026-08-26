# LuxeWear API

Base route: `/api/v{version}` (default **v1**).  
Swagger UI (Development): **`/swagger`**

Authenticate with `Authorization: Bearer <token>` after login/register.  
Guest cart may send `X-Session-Id`.

## Auth — `/api/v1/auth`

| Method | Path | Auth | Notes |
| --- | --- | --- | --- |
| POST | `/register` | Anonymous | Returns JWT + profile |
| POST | `/login` | Anonymous | |
| POST | `/refresh-token` | Anonymous | Body: `{ "refreshToken" }` |
| GET | `/me` | Bearer | |
| POST | `/change-password` | Bearer | |
| POST | `/logout` | Bearer | |

## Catalog

| Controller | Highlights |
| --- | --- |
| `/products` | GET list/filter, by id/slug, related; admin POST/PUT/DELETE |
| `/categories` | list, tree, CRUD (admin) |
| `/brands` | list, featured, CRUD (admin) |

## Shopping

| Controller | Highlights |
| --- | --- |
| `/cart` | GET, items CRUD, apply/remove coupon |
| `/wishlist` | items, move-to-cart, share |
| `/checkout` | prepare, calculate, validate, place-order |
| `/orders` | create, list, detail, cancel, status, timeline |
| `/coupons` | validate, get by code, admin CRUD |

## Content & engagement

| Controller | Highlights |
| --- | --- |
| `/cms` | homepage, pages, banners, menus, faqs, testimonials |
| `/blogs` | published posts |
| `/reviews` | by product, submit, moderate |
| `/chat` | rooms & messages |
| `/notifications` | list, mark read |

## Admin / finance

| Controller | Highlights |
| --- | --- |
| `/dashboard` | stats, sales chart |
| `/inventory` | low-stock, adjust |
| `/invoices` | generate, download |
| `/commissions` | report, by order |
| `/users` | profile & addresses |

## Health

`GET /health`

## Example

```http
POST /api/v1/auth/login
Content-Type: application/json

{ "email": "demo@luxewear.com", "password": "Customer@123!" }
```

```http
GET /api/v1/products?page=1&pageSize=20
```
