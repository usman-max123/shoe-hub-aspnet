# Shoe Hub - E-Commerce Web Application

ASP.NET Core MVC (.NET 10) · Entity Framework Core (Code-First) · SQL Server · ASP.NET Core Identity ·
Bootstrap 5 · Docker · GitHub Actions · Azure App Service + Azure SQL

A shoe store where **anyone can browse** (home, shop, search, product details) and **login is only requested
when the user acts**: add to cart, checkout, view orders/profile, or send a message.

---

## 1. Features (mapped to the assignment modules)

| # | Module | What is implemented |
|---|--------|---------------------|
| 1 | Authentication & roles | Register, login, logout, lockout after 5 wrong attempts, roles **Admin** and **Customer**, `[Authorize(Roles="Admin")]` on the whole admin area, access-denied page |
| 2 | Customer profile | View/update personal info and contact details, change password, multiple delivery addresses (add / edit / delete / set default) |
| 3 | Categories | Admin create / edit / delete (blocked while the category still has products) |
| 4 | Products | Admin CRUD, **image upload** (type + size validated), show/hide, stock, availability badges |
| 5 | Search & filter | Search by name, filter by category, sort by price / newest, paging |
| 6 | Cart | Add, change quantity, remove, live subtotal / shipping / total, stock validation |
| 7 | Orders & checkout | Choose address, Cash on Delivery, unique order number, order history, details, **status tracker**, customer cancel |
| 8 | Payment | **Cash on Delivery only** (no card data is collected or stored). Payment becomes *Paid* when the order is *Delivered* |
| 9 | Admin panel | Dashboard, products, categories, orders (status updates), customers (activate / deactivate), reviews moderation, contact messages |
| 10 | Reviews | Only customers whose order was **Delivered** can review, one review per product, admin can hide/delete |
| 11 | Reports | Sales by day, product-wise sales, order-status report, date range filter |
| 12 | Security | Identity password hashing (PBKDF2), anti-forgery tokens on every POST, server + client validation, safe file upload, no secrets in the repo, customers can only open their own orders |

Extra: dark / light theme, 3D hero + tilt cards, responsive layout, health endpoint `/health`, concurrency-safe stock.

## 2. Technology

* **Backend:** ASP.NET Core MVC 10, C#
* **Data:** EF Core 10 Code-First + Migrations, SQL Server (LocalDB in Visual Studio, SQL Server container in Docker, Azure SQL in production)
* **Auth:** ASP.NET Core Identity (cookie authentication, role based authorization)
* **Frontend:** Razor views, Bootstrap 5.3, Font Awesome, vanilla JS (3D tilt, parallax), jQuery validation
* **DevOps:** Dockerfile (multi-stage), docker-compose, GitHub Actions (CI + CD), GitHub Container Registry, Azure App Service (Linux container), Azure SQL Database
* **Tests:** xUnit (unit, validation and database-constraint tests, SQLite in-memory)

## 3. Project structure

```
ShoeHub.sln
Dockerfile  docker-compose.yml  .env.example  .dockerignore  .gitignore
.github/workflows/ci-cd.yml        CI/CD pipeline
.config/dotnet-tools.json          dotnet-ef local tool
docs/                              ER diagram, deployment guide, testing report, git plan, commands
src/ShoeHub.Web/
  Program.cs                       DI, Identity, middleware, health check
  Models/                          Entities (Product, Order, Review, ...)
  Data/                            ApplicationDbContext (relationships + constraints), DbSeeder
  Services/                        CartService, OrderService (business rules), PricingCalculator, ImageService
  Controllers/                     Public + customer controllers
  Areas/Admin/                     Admin controllers and views (role protected)
  ViewModels/  Views/  wwwroot/    UI
  Migrations/                      (you generate this, see step 5.1)
tests/ShoeHub.Tests/               xUnit tests
```

Architecture rule used everywhere: **controllers stay thin**, business rules (stock, totals, cancel, status flow)
live in `Services/`, the database enforces integrity (foreign keys, unique indexes, CHECK constraints).

## 4. Prerequisites

* Visual Studio 2026 (or VS Code) **with the .NET 10 SDK**, and the *ASP.NET and web development* workload
* SQL Server LocalDB (installed with Visual Studio) **or** Docker Desktop
* Git, and (for deployment) an Azure account + GitHub account

## 5. Run locally

### 5.1 Create the first migration (required once)
The migration files are part of your submission, so you generate them yourself:

```bash
dotnet tool restore
dotnet ef migrations add InitialCreate --project src/ShoeHub.Web --output-dir Migrations
```
(Visual Studio: *Tools > NuGet Package Manager > Package Manager Console*, default project `ShoeHub.Web`, run `Add-Migration InitialCreate`.)
Commit the generated `Migrations/` folder.

### 5.2 Option A - Visual Studio / CLI (LocalDB)
```bash
cd src/ShoeHub.Web
dotnet user-secrets set "SeedAdmin:Password" "<YourAdminPassword>"     # admin password is NOT stored in code
dotnet run
```
Open the URL shown (http://localhost:5080). In Development the database is created/migrated automatically.
Admin login: `admin@shoehub.com` / the password you set above.

### 5.3 Option B - Docker (app + SQL Server)
```bash
cp .env.example .env          # edit the passwords
docker compose up --build
```
Open http://localhost:8080 (health: http://localhost:8080/health).

## 6. Tests
```bash
dotnet test ShoeHub.sln
```

## 7. CI/CD and Azure
See **docs/DEPLOYMENT.md** (step-by-step) and **docs/COMMANDS.md** (cheat-sheet).
Pipeline: build → test → generate migration script → build Docker image → push to GHCR →
**manual approval** → backup restore point → apply migrations → deploy to Azure → smoke test.

## 8. Configuration & secrets

| Setting | Local | Docker | Azure |
|---|---|---|---|
| `ConnectionStrings:DefaultConnection` | appsettings.Development.json (LocalDB, no secret) | `.env` via compose | App Service *connection string* |
| `SeedAdmin:Password` | `dotnet user-secrets` | `.env` | App Service app setting |
| `Database:AutoMigrate` | true | true | **false** (pipeline migrates after approval) |
| `Storage:UploadsPath` | wwwroot/uploads | `/data/uploads` volume | `/home/uploads` |

Nothing secret is committed: `.env`, user-secrets and GitHub/Azure secrets hold passwords and connection strings.

## 9. Security notes
* Passwords hashed by Identity (PBKDF2 + salt); password policy: 8+ chars, upper, lower, digit, symbol.
* Anti-forgery token validated automatically on all POST requests.
* Every customer query filters by the logged-in user id (a customer cannot open another customer's order).
* Admin routes are protected by role; deactivated users cannot log in; login errors never reveal which emails exist.
* Uploads: extension + MIME + size checked, random file names, path traversal prevented.
* Only Cash on Delivery: no card number or CVV is ever collected.

## 10. Known limitations / future work
Product size variants, email notifications, online payment gateway, wishlist, coupon codes.
