# Backend Unit & Data Access Test Results (`TechStore.Tests`)

**Command Executed:** `dotnet test TechStore.sln --no-build --verbosity normal`  
**Execution Date:** 2026-11-17  
**Runner:** xUnit.net VSTest Adapter `v2.8.2` (`.NET 9.0.19`, 64-bit)  
**Overall Result:** **FAILED** (Exit Code `1`)  
**Total Executed:** `35` | **Passed:** `34` | **Failed:** `1` | **Skipped:** `0`  
**Total Duration:** `6.2832s`

---

## 1. Failed Test Record (`QA-001`)

| Field | Detail |
| :--- | :--- |
| **Test Name** | `TechStore.Tests.Services.CartServiceTests.IncrementItem_WhenValid_IncreasesCountAndReturnsNewCount` |
| **Expected Behavior** | `CartService.IncrementItem(10, "user-1")` increments `cart.Count` from `3` to `4`, calls `_unitOfWork.Complete()` once, and returns `4`. |
| **Actual Behavior** | `CartService.IncrementItem` returns `0` immediately on line `304` without incrementing count or calling `_unitOfWork.Complete()`. |
| **Reproduction Steps** | 1. Run `dotnet build TechStore.sln` in `d:\Projects\MVC\TechStore`.<br>2. Run `dotnet test TechStore.sln --no-build --verbosity normal`. |
| **Error Message** | `Expected result to be 4, but found 0 (difference of -4).` |
| **Relevant File & Line** | Test: `TechStore.Tests/Services/CartServiceTests.cs:137-156` (fails at `line 154`)<br>System Under Test: `TechStore.Services/Implementation/CartService.cs:300-308` (`line 304`: `if (cart.Product == null || !cart.Product.IsApproved || cart.Count >= cart.Product.StockQuantity) return 0;`) |
| **Severity** | `CRITICAL` (`QA-001`) |
| **Evidence** | `PROJECT_AUDIT/evidence/test-outputs/raw-build-test-audit-output.md` Section 2 |

---

## 2. Passed Tests Breakdown (`34` Passed)

| Test Class | Passed | Failed | Notes & Audit Critique |
| :--- | :---: | :---: | :--- |
| `CategoriesControllerTests` | 3 | 0 | Tests status code `200`/`404` only; never asserts response envelope (`FE-001` missed). |
| `ProductsControllerTests` | 4 | 0 | `Search_FiltersByQueryTerm` tests dead `[NonAction]` method (`QA-002`); real `SearchFullText` is 0% tested. |
| `CategoryServiceTests` | 6 | 0 | Does not test `UpdateCategory` (missed `502`-query N+1 storm `PERF-001`). |
| `ProductServiceTests` | 5 | 0 | Does not test `SearchProductsAsync`, `ProcessAndSaveImage`, `DeleteOldImage` (`SEC-006`), or seller workflows. |
| `CartServiceTests` | 12 | **1** | Only tests basic cart count math; 0% coverage of `ValidateCoupon`, `CreateStripeSessionAsync`, `ConfirmOrderPayment`, `CancelPendingOrderAsync`, and `ReleaseExpiredStockReservationsAsync`. |
| `ApplicationDbContextTests` | 4 | 0 | Uses `Microsoft.EntityFrameworkCore.InMemory` (`QA-002`), masking SQL Server cascade conflicts and LocalDB missing Full-Text Search (`DB-001`). |

---

## 3. Backend Components with 0% Automated Test Coverage

- **API Controllers (8 of 10 untested):** `AuthController`, `AccountController`, `CartsController`, `OrdersController`, `ProductReviewsController`, `SellersController`, `WishlistController`, + `GlobalExceptionHandler`.
- **MVC Controllers & Identity Pages (100% untested):** All 8 Admin controllers, all 3 Customer controllers, `ShoppingCartViewComponent`, and all 30+ Identity Razor PageModels.
- **Business Services (10 of 13 + Background Job untested):** `OrderService`, `OrderNotificationService`, `OTPService`, `TokenService`, `SellerService`, `ProductReviewService`, `WishlistService`, `DashboardService`, `HomeService`, `UserService`, `StockReservationCleanupService`.
