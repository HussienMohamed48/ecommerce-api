# Shop API: E-Commerce REST API

A REST API for an online store: catalogue, cart, checkout and order history, with real accounts and JWT bearer auth. Built with **ASP.NET Core 8**, **C#**, **Entity Framework Core** and **PostgreSQL**.

**Live demo (Swagger UI):** <https://shop-api.flyasp.net/swagger>

Sign in with the demo account below, click **Authorize**, paste the token, and try the endpoints from the browser.

| Role | Email | Password |
| --- | --- | --- |
| Customer | `demo@shop.test` | `Demo1234!` |
| Administrator | `admin@shop.test` | `Admin1234!` |

![Swagger UI with a real response from the products endpoint](docs/swagger-tryit.png)

## What it does

- **Catalogue.** 24 seeded products across 6 categories, with search, category filter, price range, in-stock filter, sorting and paging.
- **Cart.** Add, change quantity, remove, clear. One row per product per user, with the stock checked on every change.
- **Orders.** Checkout turns the cart into an order, copies prices into the order lines, decrements stock and keeps history. Orders move through `Pending`, `Paid`, `Shipped`, `Delivered`, or `Cancelled`.
- **Accounts.** Register, log in, read the current user. Passwords are hashed with PBKDF2-SHA256 and sessions are stateless JWTs.
- **Roles.** Anyone can browse the catalogue; customers manage their own cart and orders; only administrators can change products, categories and order status.

## Stack

| Layer | Choice |
| --- | --- |
| Runtime | .NET 8, ASP.NET Core Web API |
| Language | C# 12 |
| Data access | EF Core 8 with `Npgsql.EntityFrameworkCore.PostgreSQL` |
| Database | PostgreSQL (Neon serverless in production) |
| Auth | JWT bearer tokens, `Microsoft.AspNetCore.Authentication.JwtBearer` |
| Docs | Swagger / OpenAPI 3 via Swashbuckle, with XML comments |
| Hosting | IIS with the ASP.NET Core Module (MonsterASP.NET free plan) |

## Data model

```
User 1---* CartItem *---1 Product *---1 Category
     |
     +---* Order 1---* OrderItem
```

| Table | Key columns |
| --- | --- |
| `Users` | `Id`, `FullName`, `Email` (unique), `PasswordHash`, `Role`, `CreatedAt` |
| `Categories` | `Id`, `Name`, `Slug` (unique), `Description` |
| `Products` | `Id`, `Name`, `Slug` (unique), `Description`, `Price` (numeric 10,2), `Stock`, `ImageUrl`, `CategoryId`, `IsDeleted`, `CreatedAt`, `UpdatedAt` |
| `CartItems` | `Id`, `UserId`, `ProductId`, `Quantity`, `CreatedAt`, unique on (`UserId`, `ProductId`) |
| `Orders` | `Id`, `UserId`, `Status`, `Subtotal`, `Shipping`, `Total`, `ShippingAddress`, `Notes`, `CreatedAt`, `UpdatedAt` |
| `OrderItems` | `Id`, `OrderId`, `ProductId`, `ProductName`, `UnitPrice`, `Quantity` |

Two deliberate choices:

- **Products are soft deleted.** `IsDeleted` hides a product from the catalogue and clears it out of carts, but the row stays so past orders still make sense.
- **Order lines copy the product name and price.** An order records what was agreed at checkout, so it does not change when the catalogue does.

Schema changes are EF Core migrations in `Migrations/`. The app applies them at startup (`db.Database.Migrate()`), then seeds the catalogue and the demo accounts if the database is empty.

## Endpoints

| Method | Route | Auth | Description |
| --- | --- | --- | --- |
| POST | `/api/auth/register` | none | Create a customer account, returns a token |
| POST | `/api/auth/login` | none | Exchange email and password for a token |
| GET | `/api/auth/me` | Bearer | The account behind the token |
| GET | `/api/products` | none | List products: `search`, `categoryId`, `minPrice`, `maxPrice`, `inStock`, `sort`, `page`, `pageSize` |
| GET | `/api/products/{id}` | none | One product |
| POST | `/api/products` | Admin | Create a product |
| PUT | `/api/products/{id}` | Admin | Update a product |
| DELETE | `/api/products/{id}` | Admin | Soft delete a product |
| GET | `/api/categories` | none | Categories with live product counts |
| GET | `/api/categories/{id}` | none | One category |
| POST | `/api/categories` | Admin | Create a category |
| PUT | `/api/categories/{id}` | Admin | Rename a category |
| DELETE | `/api/categories/{id}` | Admin | Delete an empty category |
| GET | `/api/cart` | Bearer | The caller's cart with subtotal, shipping and total |
| POST | `/api/cart/items` | Bearer | Add a product, or increase its quantity |
| PATCH | `/api/cart/items/{id}` | Bearer | Set the quantity of one line |
| DELETE | `/api/cart/items/{id}` | Bearer | Remove one line |
| DELETE | `/api/cart` | Bearer | Empty the cart |
| GET | `/api/orders` | Bearer | The caller's orders; administrators see every order |
| GET | `/api/orders/{id}` | Bearer | One order, own only |
| POST | `/api/orders` | Bearer | Check out the cart |
| PATCH | `/api/orders/{id}/status` | Admin | Move an order through its stages |

Paged responses look like `{ items, page, pageSize, totalItems, totalPages }`.

Shipping is a flat 60 EGP, free over 2000 EGP. Both numbers sit at the top of `CartController` and `OrdersController`.

## How auth works

1. `POST /api/auth/register` or `/api/auth/login` checks the password against the stored PBKDF2-SHA256 hash (120,000 iterations, a 16-byte random salt per user, fixed-time comparison) and returns a signed JWT valid for four hours.
2. The token carries the user id, email and role. Clients send it as `Authorization: Bearer <token>`.
3. Every protected endpoint reads the user id from the token claims, never from the request body, so a customer cannot read or change another customer's cart or orders.
4. Role checks are `[Authorize(Roles = "Admin")]` on the catalogue writes and the order status changes.

The signing key comes from configuration (`Jwt:Key`) and is never in source.

## Errors

Failures return `ProblemDetails` with a stable shape, never a stack trace:

```json
{ "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "Email": ["The Email field is not a valid e-mail address."] } }
```

`400` validation, `401` missing or invalid token, `403` wrong role, `404` unknown id, `409` conflicts (duplicate email or slug, not enough stock, empty cart, non-empty category).

## Run it locally

You need the .NET 8 SDK and a PostgreSQL database; a free Neon project works.

```bash
git clone https://github.com/HussienMohamed48/ecommerce-api.git
cd ecommerce-api

export ConnectionStrings__Default="Host=localhost;Port=5432;Database=shop;Username=postgres;Password=postgres"
export Jwt__Key="a-development-signing-key-at-least-32-characters"

dotnet restore
dotnet ef database update        # creates the schema
dotnet run                       # http://localhost:5000/swagger
```

The catalogue and the two demo accounts are seeded on first start. After a model change:

```bash
dotnet ef migrations add <Name>
```

## Deploy notes

The repo ships a `Dockerfile` (SDK build stage plus an `aspnet:8.0` runtime) for container hosts, and a `web.config` for IIS. On IIS the app runs out of process behind the ASP.NET Core Module, and the connection string and the signing key arrive as environment variables in `web.config`, so nothing secret is committed. On the free MonsterASP plan the app is published with `dotnet publish` and uploaded over FTP.

Screenshots in `docs/` were taken against the deployed instance:

- `docs/swagger-tryit.png`: Swagger UI with a real 200 response from `GET /api/products`
- `docs/swagger-overview.png`: the full endpoint list

## Not included, on purpose

- No refresh tokens and no password reset. The token lasts four hours and you sign in again.
- No payment provider. `POST /api/orders` creates a `Pending` order and an administrator moves it on.
- Product images are placeholder photos from `picsum.photos`, not real product photography.
- The demo database is shared, so treat its data as disposable.
