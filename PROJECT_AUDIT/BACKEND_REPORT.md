# Backend Engineering Audit Report (`BACKEND_REPORT.md`)

**Audit Date:** 2026-11-17  
**Backend Scorecard Rating:** **48 / 100**  
**Projects Covered:** `TechStore` (MVC Backend), `TechStore.Api`, `TechStore.Services`, `TechStore.DataAccess`, `TechStore.Entities`, `TechStore.Utilities`

---

## 1. Architecture, Separation of Concerns & SOLID Evaluation

### Strengths
- Clear logical project layering (`Entities`, `DataAccess`, `Services`, `Utilities`, and presentation hosts `TechStore` MVC + `TechStore.Api`).
- Financial calculations use `decimal` (`decimal(18,2)`) consistently, timestamps use `DateTimeOffset.UtcNow`, and stock reservation atomic decrements (`UPDATE Products SET StockQuantity = StockQuantity - @count WHERE StockQuantity >= @count`) prevent negative inventory on single-item races.
- `StockReservationCleanupService` properly uses `IServiceScopeFactory` to resolve scoped services inside a singleton `BackgroundService`.

### Architectural & SOLID Violations
1. **Split-Brain Data Access (`BE-005`):** Newer features (`SellerService`, `WishlistService`, `ProductReviewService`, `OrderNotificationService`, `CouponsController`) inject `ApplicationDbContext` directly, whereas older features use `IUnitOfWork` — and four services (`CartService`, `ProductService`, `OrderService`, `DashboardService`) inject **both** `IUnitOfWork` and an optional `ApplicationDbContext? context = null`, scattering `_context!` null-reference traps across service methods (`ProductService.cs:92, 123, 155`; `CartService.cs:380`).
2. **Domain Layer Dependency Inversion Violation (`SEC-013`, `DEVOPS-002`):** `TechStore.Entities` references obsolete `Microsoft.AspNetCore.Mvc.ViewFeatures 2.1.2` for `[ValidateNever]` and `SelectListItem`, and `ICartService` / `IHomeService` leak third-party types (`Stripe.Checkout.Session`, `X.PagedList.IPagedList`) in service interfaces.
3. **DI Lifetime Disposal Hazard (`BE-005`):** `UnitOfWork.Dispose()` manually calls `_context.Dispose()` (`UnitOfWork.cs:49`) on a container-managed `Scoped` `ApplicationDbContext`.
4. **Divergent Identity Configurations:** `TechStore/Program.cs:42-43` sets `RequireConfirmedAccount = true` and `RequireUniqueEmail = true`, whereas `TechStore.Api/Program.cs:46-53` omits both options against the exact same `AspNetUsers` table!

---

## 2. Critical & High Business Logic, Payment & Concurrency Defects

| ID | Severity | Component | Defect Summary |
| :--- | :---: | :--- | :--- |
| `BE-001` | **CRITICAL** | `CartService` / `OrderService` | No Stripe webhook endpoint; `ConfirmOrderPayment` overwrites `PaymentDate` with default `0001-01-01` due to tracked-entity conflict with `ExecuteUpdateAsync` and wipes **all** user cart items; `OrderService.CancelOrder` leaves open Stripe sessions payable after releasing stock and auto-refunds/restocks already-`Shipped` orders without a Stripe `IdempotencyKey`. |
| `SEC-003` | **CRITICAL** | `CartController` / `CartService` | Overposting `OrderHeader.DiscountAmount` creates real Stripe discount coupons when session `CouponCode` is null. |
| `SEC-004` | **CRITICAL** | `CartController` / `CartService` | `CreateOrderWithoutPayment` runs in Production if `stripe:publishablekey` retains its committed `"YOUR_..."` placeholder. |
| `BE-002` | **HIGH** | `CartService` | Synchronous blocking Stripe SDK calls (`CouponService.Create`, `SessionService.Create`) execute **inside** an open SQL transaction holding exclusive `X` locks on `Products` rows, and leak orphaned Stripe coupons on rollback. |
| `BE-003` | **HIGH** | `Coupon` / `CartsController` | Coupons have zero global or per-user redemption tracking (infinite multi-order reuse) and 0% support in `TechStore.Api`. |
| `BE-004` | **HIGH** | `Admin/Order/Details.cshtml` | Button targets `asp-action="StartProccess"` while controller action is `StartProcess` -> **404 Not Found**, completely blocking Admin order processing and shipping. |
| `BE-005` | **HIGH** | `Services` / `UnitOfWork` | Sync-over-async blocking (`.GetAwaiter().GetResult()`), optional `_context = null` landmines, and manual `_context.Dispose()`. |
| `BE-006` | **HIGH** | `ProductReviewService` / `CartService` | Buyers can post "Verified" reviews before delivery and keep them after full refund; sellers can review their own products; no API review moderation exists; concurrent `AddToCart` inserts duplicate `ShoppingCart` rows. |

---

## 3. API Endpoint Consistency, Validation & Error Handling (`BE-007`–`BE-011`)

- **Inconsistent Response Envelopes (`FE-001`, `FE-003`):** `CategoriesController` wraps raw EF entities in `{ success, data }`; other controllers return DTOs directly; error responses vary unpredictably between plain strings (`BadRequest("Cart is empty.")`), anonymous objects (`NotFound(new { success = false, message = ... })`), `ValidationProblemDetails`, and `ProblemDetails` (which leaks `exception.Message` in production, `SEC-014`).
- **Missing MVC Validation & Null Guards (`BE-007`, `BE-008`):** `POSTSummary` skips `ModelState.IsValid` and `OrderHeader` shipping properties lack `[Required]`; `Product.Price` allows `<= 0`; `Admin/OrderController.Details` crashes (`500 NullReferenceException`) on unknown IDs; `Home/Index?page=0` throws `ArgumentOutOfRangeException`; blank `City`/`Address` on `Register`/`Manage` throws `DbUpdateException`; empty `Name` on `Manage/Index.cshtml:18` throws `ArgumentOutOfRangeException`.
- **Broken Production Exception Handler (`BE-009`):** `TechStore/Program.cs:107` points to `/Home/Error`, which does not exist in `Customer/HomeController`, and `Views/Shared/Error.cshtml` is a 3-byte empty file.
- **Currency Mismatch (`BE-010`):** MVC Admin labels product prices in **EGP**, while `SD.StripeCurrency = "usd"` charges those exact numbers in US Dollars.
- **File Upload Split (`FE-002`):** `TechStore.Api/Program.cs:36` configures `WebRootPath = ContentRootPath` (`TechStore.Api\`) without `app.UseStaticFiles()`, making all seller-uploaded product images return `404`.
