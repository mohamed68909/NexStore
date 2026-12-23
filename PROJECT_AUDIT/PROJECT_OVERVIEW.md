# Project Architecture & Discovery Overview (`PROJECT_OVERVIEW.md`)

**Audit Date:** 2026-11-17  
**Repository Root:** `d:\Projects\MVC\TechStore`

---

## 1. Discovered Applications, Services & Modules

Although the root `README.md` documents only a 5-project ASP.NET Core MVC monolith, complete Phase 1 repository discovery revealed an **8-component hybrid ecosystem** combining a Razor MVC application, a standalone REST Web API, and a modern React Single-Page Application (SPA):

| Module / Directory | Target / Stack | Included in `TechStore.sln`? | Documented in Root `README.md`? | Primary Role |
| :--- | :--- | :---: | :---: | :--- |
| **`TechStore/`** | ASP.NET Core `9.0` MVC + Razor Pages + Identity UI | Yes | Yes | Server-rendered Customer Storefront (`Areas/Customer`), Admin Backoffice (`Areas/Admin`), and Cookie/OAuth/OTP Identity (`Areas/Identity`). |
| **`TechStore.Api/`** | ASP.NET Core `9.0` Web API + JWT Bearer + OpenAPI | Yes | **No** | Headless REST API serving Auth/OTP, Account, Products (FTS), Categories, Cart/Stripe Checkout, Orders, Wishlist, Reviews, and Seller Center. |
| **`TechStore.React/`** | React `19.2.8` + TypeScript `~6.0.2` + Vite `8.3` + Tailwind `4.3` | **No** | **No** | Modern Customer & Seller SPA communicating with `TechStore.Api` via `/api` proxy. |
| **`TechStore.Services/`** | `.NET 9.0` Class Library (`SkiaSharp`, `Stripe.net`, `X.PagedList`) | Yes | Yes | Shared business logic (13 service interfaces, 14 implementations + `StockReservationCleanupService` `BackgroundService`). |
| **`TechStore.DataAccess/`** | `.NET 9.0` + EF Core `9.0.12` SQL Server | Yes | Yes | `ApplicationDbContext`, Generic/Specific Repositories, `UnitOfWork`, `DbInitializer`, and 14 EF Core Migrations. |
| **`TechStore.Entities/`** | `.NET 9.0` Class Library | Yes | Yes | 10 Domain Models, 8 Repository Interfaces, and 5 MVC/Shared ViewModels. |
| **`TechStore.Utilities/`** | `.NET 9.0` + `MailKit 4.10.0` | Yes | Yes | Role/status constants (`SD.cs`), `StripeData` options, and SMTP `EmailSender`. |
| **`TechStore.Tests/`** | `.NET 9.0` + `xUnit 2.9.2` + `Moq` + `FluentAssertions 8.4` | Yes | **No** | 6 test suites (`35` unit & in-memory DbContext tests). |

---

## 2. System Architecture Diagram

```mermaid
flowchart TD
    subgraph Clients["Presentation Clients"]
        BrowserMVC["Browser (Razor HTML + jQuery/BS5)"]
        ReactSPA["TechStore.React SPA (React 19 + Vite + Tailwind 4)"]
    end

    subgraph Hosts["ASP.NET Core 9.0 Web Hosts"]
        MVC["TechStore MVC Host (Cookie Auth + OAuth + Session)"]
        API["TechStore.Api Host (JWT Bearer + CORS + ProblemDetails)"]
    end

    subgraph Core["Shared Application & Domain Layers"]
        Services["TechStore.Services (Cart, Order, Product, Seller, Review, OTP, Token, CleanupJob)"]
        Utilities["TechStore.Utilities (EmailSender MailKit, SD Constants)"]
        DataAccess["TechStore.DataAccess (ApplicationDbContext, UnitOfWork, Repositories, Migrations)"]
        Entities["TechStore.Entities (Domain Models & ViewModels)"]
    end

    subgraph External["External Infrastructure & Providers"]
        SQL[("SQL Server / LocalDB")]
        Stripe["Stripe Checkout & Refunds API"]
        SMTP["SMTP Server (Gmail / Port 587)"]
        OAuth["Google & Facebook OAuth 2.0"]
    end

    BrowserMVC -->|HTTPS + AntiForgery + Cookies| MVC
    ReactSPA -->|Axios JSON + Bearer JWT| API
    MVC --> Services
    API --> Services
    Services --> DataAccess
    Services --> Utilities
    DataAccess --> Entities
    DataAccess --> SQL
    Services -->|Stripe.net 51.1.0-beta.1| Stripe
    Utilities -->|MailKit SMTP| SMTP
    MVC --> OAuth
```

---

## 3. Feature Parity Matrix (`TechStore` MVC vs `TechStore.Api` + `TechStore.React`)

| Business Capability | `TechStore` MVC | `TechStore.Api` | `TechStore.React` SPA | Audit Status / Notes |
| :--- | :---: | :---: | :---: | :--- |
| Customer Registration, Login & Email OTP | Yes | Yes | Yes | MVC has `SEC-001`/`SEC-002` critical bypasses; React has `FE-004` unverified dead-end. |
| Google & Facebook Social Login | Configured | No | No | MVC `Login.cshtml:82-84` buttons are dead `href="#"` (`BE-008`, `UX-003`). |
| Catalog Browsing & Category Filter | Paged Grid | Paged + Category | Yes | `/products` crashes in React due to `/api/categories` envelope mismatch (`FE-001`). |
| Full-Text Product Search | No UI | `GET /products/search` | Navbar + Catalog | Fails on LocalDB (`IsFullTextInstalled = 0`, `DB-001`). |
| Shopping Cart & 2h Stock Reservation | Yes | Yes | Yes | `IncrementItem` unit test fails (`QA-001`); concurrent `AddToCart` duplicates rows (`BE-006`). |
| Coupon Discounts | Admin CRUD + Checkout | **Missing** | **Missing** | Unlimited multi-redemption + overposting bug (`SEC-003`, `BE-003`). |
| Stripe Checkout & Order Confirmation | Yes (+ unguarded bypass) | Yes | Yes | Missing Stripe webhooks across entire solution (`BE-001`). |
| Customer Wishlist | No UI | `GET/POST/DELETE` | Yes | One-way add on `ProductCard`; no active heart state (`UX-003`). |
| Verified Product Reviews | Admin Moderation Only | Customer Get/Post Only | Yes | Buyers can review pre-shipping & retain after refund (`BE-006`). |
| Seller Marketplace Onboarding & Listings | Admin Moderation Only | Seller + Admin Endpoints | Seller Center Only | `/seller` crashes on categories (`FE-001`); seller images 404 (`FE-002`); no edit UI (`FE-008`). |
| Admin Dashboard, KPIs, Orders, Users, Sales Reports | Full (`Areas/Admin`) | **Missing** | **Missing** | Order processing blocked by `StartProccess` typo (`BE-004`); BS4/BS5 layout clash (`UX-001`). |

---

## 4. Database, Security & Deployment Configuration Summary
- **Database:** SQL Server via EF Core `9.0.12`; `DefaultConnection` points to `Server=(localdb)\MSSQLLocalDB;Database=TechStore` (`5` migrations applied, `9` pending on host).
- **Authentication:** MVC uses ASP.NET Core Identity Cookies + Google/Facebook OAuth + custom 6-digit email OTP; API uses 7-day `HmacSha256` JWTs + custom email OTP.
- **Deployment Artifacts Found:** `TechStore/web.config` (IIS in-process + CSP header), `TechStore/Properties/PublishProfiles/site67280.pubxml` (MSDeploy to `runasp.net`), empty `.github/workflows/`, no Dockerfiles, and `215 MB+` of local `publish_output*` archives/directories.
