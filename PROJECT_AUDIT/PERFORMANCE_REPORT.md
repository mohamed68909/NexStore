# Performance & Scalability Audit Report (`PERFORMANCE_REPORT.md`)

**Audit Date:** 2026-11-17  
**Performance Scorecard Rating:** **55 / 100**

Per Phase 8 rules, **measured results** from build/static-asset execution are strictly separated from **code-verified architectural bottlenecks & optimization opportunities** (no runtime latency metrics were fabricated, as live SQL Server execution was blocked by `DB-001` / Rule #4).

---

## 1. Actual Measured Results

| Metric | Measured Value | Tool / Source | Assessment |
| :--- | :---: | :--- | :--- |
| `.NET 9` Solution Incremental/Clean Build Time | `4.79s` | `dotnet build TechStore.sln` | Good |
| `TechStore.Tests` Execution Time (35 tests) | `6.28s` | `dotnet test TechStore.sln` | Acceptable (`InMemory` EF init takes ~2s) |
| `TechStore.React` Vite Dev Server Cold Ready Time | `1,127ms` | `npx vite --port 5173` | Good |
| `TechStore.React` `oxlint` Static Analysis (31 files) | `128ms` | `npm run lint` | Excellent |
| `TechStore.React` Production Build Time (1,976 modules) | `589ms` | `npx vite build` | Excellent |
| `TechStore.React` Production HTML Entry | `0.80 kB` (`0.42 kB` gzip) | `npx vite build` | Good |
| `TechStore.React` Production CSS Bundle | `48.93 kB` (`8.79 kB` gzip) | `npx vite build` | Good (Tailwind v4 tree-shaken) |
| `TechStore.React` Production JS Bundle (`index-szfqcicv.js`) | **`418.03 kB`** (**`126.52 kB` gzip**) | `npx vite build` | **Suboptimal (`PERF-002`)** — 100% single unsplit chunk; zero route lazy-loading |
| Largest Static Images in `TechStore/wwwroot/img/` | `photo4.jpg`: **`1.15 MB`**<br>`auth_bg_v2.png`: **`852 kB`**<br>`photo1.png`: **`662 kB`** | Filesystem byte inspection | **Heavy (`PERF-003`)** — uncompressed PNG/JPG assets; `auth_bg_v2.png` loads on Login/Register |
| Unminified/Map CSS in `TechStore/wwwroot/css/` | **`~17.6 MB`** across 24 `adminlte*` files | Filesystem byte inspection | **Bloated (`PERF-003`)** — unused AdminLTE variants & source maps shipped |
| Uploaded Product Image Processing (`ProcessAndSaveImage`) | Resized `<= 800px` wide @ `WebP q=75` | `ProductService.cs:228-238` | **Good** (`8 kB`–`83 kB` typical `.webp` output), except unbounded pre-decode OOM risk (`SEC-006`) |

---

## 2. Code-Verified Backend, Database & Frontend Bottlenecks

### 2.1 [HIGH] `PERF-001` — Full-Table Tracked Materialization on Every Catalog API Call & `502`-Query N+1 Storm
- **Full-Table Load (`ProductsController.cs:40-52, 82-85, 146-156` + `GenericRepository.cs:24-35`):** `GetAllProducts()` executes `SELECT * FROM Products INNER JOIN Categories` **without `AsNoTracking()`**, instantiates and tracks every row in EF Core's ChangeTracker, and only *then* filters `IsApproved`, sorts, and paginates `.Skip().Take()` in C# memory! `OrderService.GetAllOrders()` similarly loads and tracks every order + `ApplicationUser` in history.
- **N+1 Query Storm (`CategoryService.cs:34-46` + `ProductRepository.cs:16-32`):** Renaming a category loops over every product in that category and runs `_context.Products.FirstOrDefault(x => x.Id == product.Id)` per item (`N + 2` synchronous SQL `SELECT`s).

### 2.2 [HIGH] `BE-002` & `BE-005` — Thread-Pool Starvation & SQL Lock Contention
- `CartService.CreateStripeSessionAsync` holds exclusive SQL `UPDATE` locks on `Products` rows while making synchronous outbound HTTP calls to Stripe (`CouponService().Create`, `SessionService().Create`).
- `.GetAwaiter().GetResult()` in `CartService.ConfirmOrderPayment`, `CreateStripeSession`, and `CreateOrderWithoutPayment` blocks request threads synchronously over async I/O.
- `StockReservationCleanupService` (`BE-009`) executes unbounded sequential Stripe HTTP calls + an N+1 `OrderHeaders` lookup per expired order.

### 2.3 [MEDIUM] `PERF-002` & `PERF-003` — Frontend Rendering, Caching & Query Round-Trips
- **No Route Splitting:** `TechStore.React/src/App.tsx:9-19` eagerly bundles all 11 pages (`SellerCenterPage`, `CheckoutPage`, `AccountPage`, `OrdersPage`, etc.) into one `418 kB` JS file.
- **Unmemoized Contexts & Cart Skeleton Re-mounts:** `AuthContext` and `CartContext` recreate value objects on every render, and `CartContext` sets `isLoading = true` on every `+/-` click, unmounting and re-mounting the entire `CartDrawer` list.
- **Unused Dependencies:** `@headlessui/react` and `clsx` in `TechStore.React/package.json`, `Microsoft.EntityFrameworkCore.Sqlite` in `TechStore.csproj`, and duplicate jQuery/Toastr loads in `_Dashboard.cshtml` + `_Toaster.cshtml`.
- **Sliding Cache Without Absolute Expiry (`DashboardService.cs:49-52`):** `"dashboard_stats"` uses `SlidingExpiration = 60s` without `AbsoluteExpirationRelativeToNow`, keeping stale KPIs cached indefinitely under steady admin traffic.
- **Multi-Query Round-Trips:** `ProductReviewService.GetApprovedAsync` (`3` sequential DB queries) and `ProductService.SearchProductsAsync` (`3` sequential DB queries) can each be consolidated into `1–2` queries.
