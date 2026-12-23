# Database, Schema & Migration Audit Report (`DATABASE_REPORT.md`)

**Audit Date:** 2026-11-17  
**Database Scorecard Rating:** **46 / 100**  
**ORM / Engine:** Entity Framework Core `9.0.12` on Microsoft SQL Server (`ApplicationDbContext : IdentityDbContext<ApplicationUser>`)

---

## 1. Schema Overview & Positive Engineering Practices

- **Entities Mapped (`10` domain + ASP.NET Core Identity tables):** `Categories`, `Products`, `AspNetUsers` (`ApplicationUser`), `ShoppingCarts`, `OrderHeaders`, `OrderDetails`, `SellerProfiles`, `WishlistItems`, `ProductReviews`, `Coupons`.
- **Strengths Verified:**
  - All monetary columns (`Products.Price`, `OrderHeaders.TotalPrice`, `OrderHeaders.DiscountAmount`, `OrderDetails.Price`, `Coupons.DiscountValue`, `Coupons.MinimumOrderAmount`) explicitly specify `decimal(18,2)` (`ApplicationDbContext.cs:21-26`).
  - All date/time columns standardized to timezone-aware `datetimeoffset` (`20260421125535_StandardizeToDateTimeOffset`).
  - String columns carry explicit `[MaxLength]` constraints (`20260522133551_AddMaxLengthConstraints`), avoiding unbounded `nvarchar(max)` on indexed columns.
  - Unique constraints properly guard `Categories.Name`, `Coupons.Code`, `SellerProfiles.ApplicationUserId`, `WishlistItems(ApplicationUserId, ProductId)`, and `ProductReviews(ApplicationUserId, ProductId)`.

---

## 2. Critical & High Database Findings

### 2.1 [CRITICAL] `DB-001` — Migration `20261006103334_AddProductSearchTextAndFullTextIndex` Fails on Configured LocalDB (`IsFullTextInstalled = 0`) & Converging Cascade Paths (`Msg 1785`)
- **Empirical Evidence:**
  - Read-only `dotnet ef migrations list` against `(localdb)\MSSQLLocalDB` (`DefaultConnection` in both `appsettings.json` files) showed 5 applied migrations and **9 pending migrations** (`20261006...`–`20261007...`).
  - Read-only `SELECT SERVERPROPERTY('IsFullTextInstalled')` on `(localdb)\MSSQLLocalDB` (`Express Edition 15.0.4382.1`) returned **`0`**.
- **Failure Mechanics:**
  1. `20261006103334_AddProductSearchTextAndFullTextIndex.cs:13-41` adds `Products.SearchText` transactionally, then runs `CREATE FULLTEXT CATALOG` and `CREATE FULLTEXT INDEX` with `suppressTransaction: true`. On LocalDB / SQL Express without Advanced Services, EF Core commits `AddColumn("SearchText")` and then crashes on `CREATE FULLTEXT CATALOG` (`Msg 7609`) without recording the migration in `__EFMigrationsHistory` — leaving the schema permanently broken on retry!
  2. `DbInitializer.cs:42-46` catches and swallows the `SqlException`, booting the web host against an unmigrated database missing `IsApproved`, `StockQuantity`, `SellerProfiles`, `WishlistItems`, `ProductReviews`, and `Coupons`.
  3. `20261006113311_AddVerifiedProductReviews.cs:34-52` introduces converging `Cascade` + `SetNull` paths from `AspNetUsers` to `ProductReviews` (via `ApplicationUserId` `Cascade`, `Products` `Cascade`, and `OrderHeaders` `Cascade -> SetNull`), causing SQL Server `Msg 1785` on fresh database creation.

### 2.2 [HIGH] `DB-002` — Destructive `DeleteBehavior.Cascade` Wipes Historical Financial Order Records
- `OrderDetail -> Product` (`Cascade`), `Product -> Category` (`Cascade`), and `OrderHeader -> ApplicationUser` (`Cascade`) mean deleting a category, product, or user (`DeletePersonalData`) hard-deletes historical paid `OrderDetails` and `OrderHeaders`, corrupting revenue reports (`DashboardService.GetSalesReportAsync`) and tax/audit records. `OrderService.DeleteOrder` also exposes hard-deletion of paid orders.

---

## 3. Indexing, Query Efficiency, Concurrency & Operational Gaps

- **Missing Indexes (`DB-003` — MEDIUM):**
  - `OrderHeaders(StockReservationStatus, StockReservationExpiresAt)` (filtered `WHERE StockReservationStatus = 'Reserved'`) — scanned every 5 minutes by `StockReservationCleanupService`.
  - `OrderHeaders(SessionId)` — needed for Stripe session/webhook lookups.
  - `ShoppingCarts(ApplicationUserId, ProductId)` **UNIQUE** — currently two non-unique single-column indexes, allowing duplicate cart rows under concurrent `AddToCart` (`BE-006`).
  - `Products(IsApproved, CategoryId)` — storefront catalog filter predicate.
  - `SellerProfiles(Status)` — admin seller moderation filter.
- **Missing `CHECK` Constraints (`DB-003`):** No SQL `CHECK` constraints enforce `Price > 0`, `StockQuantity >= 0`, `ShoppingCarts.Count > 0`, or `Rating BETWEEN 1 AND 5`.
- **Query & Concurrency Inefficiencies (`PERF-001`, `BE-002`, `DB-004`):**
  - `GenericRepository.GetAll` omits `AsNoTracking()` and materializes entire tables before `ProductsController` paginates in memory (`PERF-001`).
  - `CategoryService.UpdateCategory` triggers an `N + 2` `SELECT` storm via `ProductRepository.Update` (`PERF-001`).
  - `CreateStripeSessionAsync` holds exclusive `X` locks on `Products` rows across external synchronous Stripe HTTP calls (`BE-002`), and `MultipleActiveResultSets=true` (`MARS`) + `Encrypt=False` are enabled in `DefaultConnection` (`appsettings.json:10`) without `READ_COMMITTED_SNAPSHOT` (`RCSI`, `DB-004`).
- **Sensitive Data in SQL (`SEC-007`):** `AspNetUsers.OTPCode` stores 6-digit MFA codes in plaintext rather than HMAC-SHA256 hashes.
- **Backup & Recovery (`DB-004`):** Zero backup scripts, retention policies, or Point-in-Time Recovery (PITR) runbooks exist in the repository.
