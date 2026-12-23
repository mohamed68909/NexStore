# Medium Severity Issues (`MEDIUM` — 18 Issues)

Every issue below is a **confirmed** defect affecting functionality, security defense-in-depth, usability, reliability, performance, or DevOps readiness.

---

## SEC-015 — State-Changing `GET /Customer/Cart/CancelCheckout`, Sequential Order ID Enumeration & Missing Seller Role/Lockout Enforcement

- **Issue ID:** `SEC-015`
- **Title:** State-Changing `GET /Customer/Cart/CancelCheckout`, Sequential Order ID Enumeration & Unauthenticated Notification Trigger, and Missing Seller Role/Lockout Checks
- **Category:** Security (`OWASP A01:2021 — Broken Access Control / CSRF`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` (`CartController`), `TechStore.Api` (`OrdersController`, `CartsController`, `SellersController`), `UserService`
- **Exact File Path:** `TechStore/Areas/Customer/Controllers/CartController.cs`, `TechStore.Api/Controllers/OrdersController.cs`, `TechStore.Api/Controllers/CartsController.cs`, `TechStore.Api/Controllers/SellersController.cs`, `TechStore.Services/Implementation/UserService.cs`
- **Line Numbers:** `CartController.cs:109–117`; `OrdersController.cs:42–54`; `CartsController.cs:130–136`; `SellersController.cs:10, 72–166`; `UserService.cs:25–46`
- **Description:**
  1. `CartController.CancelCheckout(int id)` is `[HttpGet]` with sequential integer `id` and no signed per-session nonce; a cross-site `<img>` tag visited by an authenticated shopper can expire their active Stripe checkout session and release reserved stock.
  2. `OrdersController.GetOrderDetails(int id)` returns `404` for non-existent IDs vs `401` for other users' IDs (enabling sequential order volume enumeration).
  3. `CartsController.ConfirmCheckout(int orderId)` unconditionally invokes `await _orderNotificationService.NotifyPaymentConfirmedAsync(orderId)` and returns `200 OK` even when `orderId` belongs to another user!
  4. `SellersController` product endpoints check only `[Authorize]` + `SellerProfile.Status == Approved` (not `[Authorize(Roles = SD.SellerRole)]` or account lockout), and `UserService.LockUnlockUser` neither sets `LockoutEnabled = true` nor calls `UpdateSecurityStampAsync`.
- **Steps to Reproduce:** Inspect `CartController.cs:109–117`, `OrdersController.cs:46–53`, `CartsController.cs:130–136`, `SellersController.cs:10, 72`, and `UserService.cs:36`.
- **Expected Behavior:** Bind `CancelCheckout` to a signed state token or Stripe `session_id`; return uniform `404` on unauthorized order lookup; verify ownership before sending order notifications; enforce `[Authorize(Roles = SD.SellerRole)]` and proper `UserManager` lockout + `SecurityStamp` rotation.
- **Actual Behavior:** Cross-site GET can cancel pending checkouts, sequential IDs leak order counts/trigger emails, and locked/demoted users retain seller/session access.
- **Evidence:** Direct controller/service inspection at cited lines.
- **Business Impact:** Checkout disruption, order count leakage, and incomplete enforcement of administrative user lockouts.
- **Recommended Solution:** Pass a signed `cancelToken` in `CancelCheckout` URLs, filter `OrderHeaders` by `(Id, ApplicationUserId)` in SQL, return a status enum from `ConfirmOrderPayment`, add `[Authorize(Roles = SD.SellerRole)]`, and use `UserManager.SetLockoutEndDateAsync` + `UpdateSecurityStampAsync`.
- **Estimated Complexity:** Medium (3 hours)

---

## SEC-016 — Account Enumeration Across Identity/API Endpoints & Missing Explicit Cookie / HTTP Security Headers

- **Issue ID:** `SEC-016`
- **Title:** Account Enumeration Across Identity/API Endpoints & Missing Explicit `CookieSecurePolicy.Always`, `SameSite`, and Security Response Headers
- **Category:** Security (`OWASP A05:2021 — Security Misconfiguration` / `A07:2021`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` (`Login.cshtml.cs`, `ForgotPassword.cshtml.cs`, `Program.cs`, `web.config`) & `TechStore.Api` (`Program.cs`)
- **Exact File Path:** `TechStore/Areas/Identity/Pages/Account/Login.cshtml.cs`, `TechStore/Program.cs`, `TechStore/web.config`, `TechStore.Api/Program.cs`
- **Line Numbers:** `Login.cshtml.cs:125–129, 176–181`; `ForgotPassword.cshtml.cs:59–69`; `TechStore/Program.cs:33–46, 80`; `web.config:4–36`
- **Description:**
  1. `Login.cshtml.cs` explicitly returns `"Email not found."` (`line 127`) vs `"Invalid login attempt."`, and `ForgotPassword`, `Register`, `ConfirmEmail`, and `POST /api/auth/register` return distinct messages/status codes revealing valid accounts.
  2. `TechStore/Program.cs:80` calls `AddSession()` without `Cookie.SecurePolicy = CookieSecurePolicy.Always` or explicit `IdleTimeout`, and Identity application cookies are not explicitly hardened.
  3. Neither `TechStore/web.config` nor `TechStore.Api/Program.cs` sets `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY` (or CSP `frame-ancestors 'none'`), `Referrer-Policy: strict-origin-when-cross-origin`, or `Permissions-Policy`, and `TechStore.Api` omits `app.UseHsts()` in production.
- **Steps to Reproduce:** Inspect `Login.cshtml.cs:125–129`, `TechStore/Program.cs:80`, `TechStore/web.config:5–35`, and `TechStore.Api/Program.cs:154–177`.
- **Expected Behavior:** Uniform `"Invalid email or password."` / generic reset responses, `CookieSecurePolicy.Always` in production, HSTS on API, and standard security headers on all HTTP responses.
- **Actual Behavior:** Explicit account-existence messages and missing browser defense-in-depth headers.
- **Evidence:** `Login.cshtml.cs:127`: `ModelState.AddModelError(string.Empty, "Email not found.");`.
- **Business Impact:** Facilitates targeted credential stuffing/phishing and clickjacking/MIME-sniffing risks.
- **Recommended Solution:** Unify auth error messages, configure `ConfigureApplicationCookie` and `AddSession` cookie policies, and add security-header middleware + `app.UseHsts()` to both web hosts.
- **Estimated Complexity:** Low (2 hours)

---

## BE-007 — Missing `ModelState.IsValid`, Null Checks, Shipping `[Required]` Attributes, Positive Price Validation & Order State-Machine Guards

- **Issue ID:** `BE-007`
- **Title:** Missing `ModelState.IsValid`, Null Checks, Shipping `[Required]` Attributes, Positive Price Range & Order State-Machine Guards in MVC Controllers
- **Category:** Backend (`Input Validation & Fault Tolerance`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` MVC Controllers & `TechStore.Entities` (`OrderHeader`, `Product`)
- **Exact File Path:** `TechStore/Areas/Customer/Controllers/CartController.cs`, `TechStore/Areas/Admin/Controllers/OrderController.cs`, `ProductController.cs`, `CategoryController.cs`, `Customer/Controllers/HomeController.cs`, `TechStore.Entities/Models/OrderHeader.cs`, `Product.cs`
- **Line Numbers:** `CartController.cs:60–85`; `Admin/OrderController.cs:35–76`; `ProductController.cs:33–75`; `CategoryController.cs:29–86`; `HomeController.cs:21–65`; `OrderHeader.cs:59–69`; `Product.cs:28–29`
- **Description:**
  1. `CartController.POSTSummary` ignores `ModelState.IsValid`, and `OrderHeader.Name`, `Address`, `City`, and `PhoneNumber` lack `[Required]` — allowing paid orders with completely empty shipping details.
  2. `Product.Price` (`Product.cs:28–29`) lacks `[Range(typeof(decimal), "0.01", "1000000")]`, allowing `0` or negative prices in MVC Admin (`ProductController.Create`/`Edit`), where invalid `ModelState` also fails to repopulate `productVM.CategoryList` (`lines 43, 66`), crashing or rendering an empty dropdown; non-image uploads throw unhandled `500`s; duplicate `Category.Name` throws unhandled `500 DbUpdateException`.
  3. `Admin/OrderController.Details(int orderid)` (`line 37`) omits `if (vm.OrderHeader == null) return NotFound()`, throwing a `500 NullReferenceException` on invalid IDs; `StartProcess` and `StartShip` allow shipping unpaid/cancelled orders without server-side `Carrier`/`TrackingNumber` checks; Admin `CancelOrder` lacks `try/catch` around `StripeException` / `InvalidOperationException`.
  4. `Customer/HomeController.Index(int? page)` (`line 23`) crashes with `ArgumentOutOfRangeException` on `/?page=0` or `/?page=-1`, and `POST Details(ShoppingCart)` binds the entity `Id` directly (`500 SqlException` on `IDENTITY_INSERT`).
- **Steps to Reproduce:** Inspect each cited controller action and entity model annotation.
- **Expected Behavior:** Validate `ModelState.IsValid` on all POST actions, enforce `[Required]` shipping DTO fields and `[Range]` on `Price`, return `404` when entities are missing, clamp `page >= 1`, and enforce valid order status transitions.
- **Actual Behavior:** Blank-address orders, zero/negative admin product prices, and multiple unhandled HTTP `500` crashes on edge inputs.
- **Evidence:** Direct inspection of `OrderHeader.cs:59–69`, `Product.cs:28–29`, `Admin/OrderController.cs:35–76`, and `HomeController.cs:23`.
- **Business Impact:** Unshippable paid orders with missing addresses, pricing errors, and frequent HTTP `500` errors on invalid inputs.
- **Recommended Solution:** Add `[Required]`/`[Range]` annotations on dedicated input DTOs, repopulate `CategoryList` on validation failure, clamp pagination parameters, and add null + state-machine guards in `OrderService`/`OrderController`.
- **Estimated Complexity:** Medium (4 hours)

---

## BE-008 — MVC Identity Defects: Null `City`/`Address` `500` Crashes, Unconfirmed Admin-Created Accounts, `ExternalLogin` Bugs & Dead `Editor` Role

- **Issue ID:** `BE-008`
- **Title:** MVC Identity Defects: Null `City`/`Address` `DbUpdateException`, Admin-Created Users Stuck Unconfirmed, Unvalidated `RoleRadio`, `ExternalLogin` Bugs & Dead `Editor` Role
- **Category:** Backend (`Identity & Role Management`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` Identity Pages & Admin Controllers
- **Exact File Path:** `TechStore/Areas/Identity/Pages/Account/Register.cshtml.cs`, `Manage/Index.cshtml.cs`, `Manage/Index.cshtml`, `ExternalLogin.cshtml.cs`, `Areas/Admin/Controllers/UsersController.cs`
- **Line Numbers:** `Register.cshtml.cs:89–93, 154–160`; `Manage/Index.cshtml.cs:67–71`; `Manage/Index.cshtml:18`; `ExternalLogin.cshtml.cs:155–190`; `UsersController.cs:34–42`
- **Description:**
  1. `RegisterModel.InputModel` and `Manage/IndexModel.InputModel` omit `[Required]` on `City` and `Address`, while `AspNetUsers.City`/`Address` are `NOT NULL` in SQL — submitting empty values throws an unhandled `500 DbUpdateException`.
  2. When an Admin registers a user (`Register.cshtml.cs:154–160`), neither `EmailConfirmed = true` nor an OTP is set, leaving the user permanently unable to sign in, and `Request.Form["RoleRadio"]` is passed to `AddToRoleAsync` without allowlist validation.
  3. `ExternalLogin.cshtml.cs` creates users with `Name = ""` (which crashes `Manage/Index.cshtml:18` `@Model.Input.Name.Substring(0, 1)` with `ArgumentOutOfRangeException`!) and never assigns `SD.CustomerRole`.
  4. `SD.EditorRole` is seeded and assignable on registration, yet all 8 Admin controllers hardcode `[Authorize(Roles = SD.AdminRole)]`, giving `Editor` zero permissions anywhere; `UsersController.LockUnlock` also lacks a self-lockout guard (`id == currentUserId`).
- **Steps to Reproduce:** Inspect `Register.cshtml.cs:89–93, 154–160`, `Manage/Index.cshtml:18`, `ExternalLogin.cshtml.cs:155–190`, and `[Authorize]` attributes across `Areas/Admin/Controllers/*.cs`.
- **Expected Behavior:** Validate `[Required]` `City`/`Address` (or allow empty string default), confirm/OTP admin-created users with allowlisted roles, safely guard empty `Name` in `Manage/Index.cshtml`, prevent admin self-lockout, and either authorize `Editor` on content controllers (`Product`, `Category`, `ProductReviews`, `Coupons`) or remove the unused role.
- **Actual Behavior:** HTTP `500` crashes on blank `City`/`Address`/`Name`, unusable admin-created users, and a non-functional `Editor` role.
- **Evidence:** `Manage/Index.cshtml:18` (`@Model.Input.Name.Substring(0, 1).ToUpper()`) and `Register.cshtml.cs:154–160`.
- **Business Impact:** Broken social/profile flows, broken admin user provisioning, and dead role configuration.
- **Recommended Solution:** Add `[Required]` to `City`/`Address`, validate `RoleRadio` against `{ Admin, Editor, Customer }` and set `EmailConfirmed = true` for admin-provisioned accounts, guard `string.IsNullOrEmpty(Model.Input?.Name)` in `Manage/Index.cshtml`, block `id == currentUserId` in `LockUnlock`, and wire `EditorRole` to catalog controllers.
- **Estimated Complexity:** Medium (3 hours)

---

## BE-009 — Broken MVC Production `/Home/Error` Pipeline (`404` + 3-Byte `Error.cshtml`) & `StockReservationCleanupService` Unbounded Loop

- **Issue ID:** `BE-009`
- **Title:** Broken MVC Production `/Home/Error` Pipeline (`404` + 3-Byte Empty `Error.cshtml`) & `StockReservationCleanupService` Unbounded Loop / N+1 Query
- **Category:** Backend (`Reliability, Error Handling & Background Jobs`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` (`Program.cs`, `Error.cshtml`, `HomeController`) & `TechStore.Services` (`StockReservationCleanupService`, `CartService`)
- **Exact File Path:** `TechStore/Program.cs`, `TechStore/Views/Shared/Error.cshtml`, `TechStore/Areas/Identity/Pages/Error.cshtml`, `TechStore.Services/Implementation/StockReservationCleanupService.cs`, `TechStore.Services/Implementation/CartService.cs`
- **Line Numbers:** `TechStore/Program.cs:107`; `Views/Shared/Error.cshtml:1`; `StockReservationCleanupService.cs:21–43`; `CartService.cs:446–498`
- **Description:**
  1. `TechStore/Program.cs:107` registers `app.UseExceptionHandler("/Home/Error")` in non-Development environments, but `Customer/HomeController` has **no `Error` action**, and both `TechStore/Views/Shared/Error.cshtml` and `TechStore/Areas/Identity/Pages/Error.cshtml` are **3-byte empty files (UTF-8 BOM only)**! Unhandled exceptions in Production fail with a secondary `404` or blank white screen.
  2. `StockReservationCleanupService` (`line 27`) waits 5 minutes before its first run after startup, passes no `CancellationToken` into `ReleaseExpiredStockReservationsAsync()` (`CartService.cs:446`), fetches all expired order IDs without `.Take(batchSize)` (`line 450`), re-queries each order inside a `foreach` loop (`line 461` N+1), and makes sequential Stripe HTTP calls without cancellation support.
- **Steps to Reproduce:** Check file size of `TechStore/Views/Shared/Error.cshtml` (`3` bytes), search `HomeController.cs` for `Error` (missing), and inspect `CartService.cs:446–498`.
- **Expected Behavior:** Implement `[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)] public IActionResult Error()` with a user-friendly `Error.cshtml` view, and batch/cancel `ReleaseExpiredStockReservationsAsync(CancellationToken)` projecting `{ Id, SessionId }` in a single `.Take(100)` query.
- **Actual Behavior:** Production exceptions hit a missing `/Home/Error` route / empty file, and reservation cleanup runs unbatched N+1 loops without shutdown cancellation.
- **Evidence:** `Views/Shared/Error.cshtml` (3 bytes) & `CartService.cs:450–465`.
- **Business Impact:** Blank/404 screens during production errors and slow shutdowns / Stripe rate-limit spikes after abandoned checkout bursts.
- **Recommended Solution:** Add `HomeController.Error()` + complete `Views/Shared/Error.cshtml` and `Identity/Pages/Error.cshtml`, and refactor `ReleaseExpiredStockReservationsAsync` to accept `CancellationToken`, batch `.Take(100)`,project `{ Id, SessionId }` once, and notify customers when recovering paid sessions.
- **Estimated Complexity:** Low–Medium (2–3 hours)

---

## BE-010 — Dead `result < 0` Check in `CartsController.Remove`, Seller Stock Edits Unpublishing Live Listings, `ProductRepository.Update` Field Drop & Currency Mismatch

- **Issue ID:** `BE-010`
- **Title:** Dead `result < 0` Check in `CartsController.Remove`, Seller Stock Edits Unpublishing Live Listings, `ProductRepository.Update` Field Drop & `EGP` vs `usd` Currency Mismatch
- **Category:** Backend (`Marketplace, Cart & Pricing Consistency`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.Api` (`CartsController`), `TechStore.Services` (`ProductService`), `TechStore.DataAccess` (`ProductRepository`), `TechStore` Admin Views, `SD.cs`
- **Exact File Path:** `TechStore.Api/Controllers/CartsController.cs`, `TechStore.Services/Implementation/ProductService.cs`, `TechStore.DataAccess/Implementation/ProductRepository.cs`, `TechStore/Areas/Admin/Views/Product/Create.cshtml`, `TechStore.Utilities/SD.cs`
- **Line Numbers:** `CartsController.cs:82`; `ProductService.cs:140`; `ProductRepository.cs:21–31`; `Product/Create.cshtml:47`; `Product/Edit.cshtml:40`; `SD.cs:48`
- **Description:**
  1. `CartsController.Remove` (`line 82`) checks `if (result < 0) return NotFound(...)`, but `CartService.RemoveItem` (`CartService.cs:328`) returns `0` when not found/unauthorized — making the `404` branch unreachable dead code.
  2. `ProductService.UpdateSellerProduct` (`line 140`) unconditionally sets `product.IsApproved = false` even when a seller only restocks `StockQuantity`, delisting live products until an admin re-reviews them; conversely, `ProductRepository.Update` (`lines 21–31`) omits `IsApproved` and `SellerProfileId` when copying fields.
  3. Admin `Product/Create.cshtml:47` and `Edit.cshtml:40` label prices in **EGP**, whereas `SD.StripeCurrency` (`SD.cs:48`) is hardcoded to **`"usd"`** and React displays `$` — charging EGP numerical amounts as US Dollars on Stripe (~50x overcharge if entered in EGP!).
- **Steps to Reproduce:** Inspect `CartsController.cs:82` vs `CartService.cs:328`, `ProductService.cs:140`, `ProductRepository.cs:21–31`, and `Product/Create.cshtml:47` vs `SD.cs:48`.
- **Expected Behavior:** Return `-1` (or `bool`) when `RemoveItem` target is missing; keep `IsApproved = true` when only `StockQuantity` changes; align UI currency labels and `SD.StripeCurrency` to a single configured store currency.
- **Actual Behavior:** Dead `404` check, delisted seller inventory on stock updates, and contradictory `EGP` vs `USD` pricing labels/charges.
- **Evidence:** `Product/Create.cshtml:47` (`EGP`) vs `SD.cs:48` (`public const string StripeCurrency = "usd";`).
- **Business Impact:** Severe pricing confusion / potential 50x Stripe currency mismatch and seller operational friction.
- **Recommended Solution:** Standardize currency configuration (`StoreSettings:CurrencyCode` / `CurrencySymbol`) across MVC, API, React, and Stripe; only require re-approval when seller edits `Name`, `Description`, `Price`, `CategoryId`, or `Img`; and return `-1` from `CartService.RemoveItem` when not found.
- **Estimated Complexity:** Low (2 hours)

---

## FE-007 — Missing `AbortController`, Unreset Route-Param State Locking `ProductDetailsPage` & Unhandled Promise Rejections Rendering Blank Voids

- **Issue ID:** `FE-007`
- **Title:** Missing `AbortController` Request Cancellation, Unreset Route-Param State (`notFound` & `count` Locking `ProductDetailsPage`), and Blank Voids on API Failure
- **Category:** Frontend (`Async Data Fetching, State Management & Error States`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100% — Blank void & unhandled rejections verified live on `http://localhost:5173`)
- **Affected Component:** `TechStore.React` (`HomePage.tsx`, `ProductsPage.tsx`, `ProductDetailsPage.tsx`, `OrderDetailPage.tsx`, `Navbar.tsx`)
- **Exact File Path:** `TechStore.React/src/pages/Home/HomePage.tsx`, `ProductsPage.tsx`, `ProductDetailsPage.tsx`, `OrderDetailPage.tsx`, `src/components/Navbar.tsx`
- **Line Numbers:** `HomePage.tsx:22–36`; `ProductsPage.tsx:28–50, 152–164`; `ProductDetailsPage.tsx:19–38`; `OrderDetailPage.tsx:10–20`; `Navbar.tsx:23–42`
- **Description:**
  1. **Live-Verified Unhandled Rejections & Blank Voids:** Neither `HomePage.tsx` (`lines 22–36`) nor `ProductsPage.tsx` (`lines 28–46`) has a `catch` block around catalog fetches. Live browser testing confirmed `Uncaught (in promise) AxiosError` in console and a **completely blank white void** (no error message or retry button) when API requests fail!
  2. **Unreset `:id` State Locks `ProductDetailsPage` (`lines 21–22, 31–38`):** Navigating from an invalid `/products/99999` (`notFound = true`) to a valid product via Navbar search autocomplete never resets `setNotFound(false)` or `setCount(1)` — permanently displaying `"Product not found"` or carrying over `count = 10` onto a low-stock product!
  3. **Zero `AbortController` Usage:** Rapid filter changes on `ProductsPage` or typing then clearing `Navbar` search autocomplete allows stale in-flight HTTP responses to overwrite current state or reopen the search dropdown on an empty input.
- **Steps to Reproduce:** Inspect `HomePage.tsx:22–36`, `ProductsPage.tsx:28–46`, `ProductDetailsPage.tsx:31–38`, and see live browser console logs in `PROJECT_AUDIT/evidence/logs/database-and-browser-audit-log.md`.
- **Expected Behavior:** Every `useEffect` fetch passes an `AbortSignal` (`controller.abort()` on cleanup), resets error/`notFound`/`count` state on route param change, and renders an explicit error banner with a **"Retry"** button on failure.
- **Actual Behavior:** Uncaught promise rejections, blank white content areas, stale search popovers, and stuck `"Product not found"` states.
- **Evidence:** Live console error `Uncaught (in promise) AxiosError: Request failed with status code 502` on `/` and `/products`.
- **Business Impact:** Poor resilience to network hiccups and broken client-side navigation between products.
- **Recommended Solution:** Add `AbortController` support to service methods, reset `setNotFound(false)` and `setCount(1)` in `ProductDetailsPage`'s `[id]` effect, and add `error` state + retry UI to `HomePage` and `ProductsPage`.
- **Estimated Complexity:** Medium (3 hours)

---

## FE-008 — Incomplete React SPA Flows (Ignored Sort on Category/Search, Missing Seller Edit UI, Missing Review Pagination, Wrong `"Rejected"` Order Badge & Missing RBAC)

- **Issue ID:** `FE-008`
- **Title:** Incomplete React SPA Flows: Sort Ignored on Category/Search, Missing Seller Edit UI, Missing Review Pagination, `"Rejected"` Orders Shown as `"Pending"` & Missing RBAC
- **Category:** Frontend (`Feature Completeness & UI Accuracy`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.React` (`ProductsPage.tsx`, `SellerCenterPage.tsx`, `ProductDetailsPage.tsx`, `OrdersPage.tsx`, `CheckoutPage.tsx`, `ProtectedRoute.tsx`)
- **Exact File Path:** `TechStore.React/src/pages/Products/ProductsPage.tsx`, `SellerCenterPage.tsx`, `ProductDetailsPage.tsx`, `OrdersPage.tsx`, `CheckoutPage.tsx`, `src/components/ProtectedRoute.tsx`
- **Line Numbers:** `ProductsPage.tsx:31–41, 82–90`; `SellerCenterPage.tsx:69–105`; `ProductDetailsPage.tsx:232–257`; `OrdersPage.tsx:9–16, 71`; `CheckoutPage.tsx:17–22`; `ProtectedRoute.tsx:5–14`
- **Description:**
  1. `ProductsPage.tsx:36–40` passes `sortBy`/`sortDesc` only to `productService.getAll`, silently ignoring the Sort dropdown whenever a category filter or search query is active.
  2. `SellerCenterPage` and `sellerService.ts` omit `PUT /api/sellers/products/{id}`, leaving sellers unable to edit prices, descriptions, images, or stock; rejected seller products display `"Pending review"` (`line 102`).
  3. `ProductDetailsPage.tsx` omits pagination for reviews 11+ and places the `"Your last review was rejected..."` notice inside an unreachable `!reviewEligibility.canReview` branch (`lines 242–243`).
  4. `OrdersPage.tsx:9–16` omits `"Rejected"` from `statusConfig`, displaying rejected orders with a yellow **`"Pending"`** badge!
  5. `CheckoutPage.tsx:17–22` never pre-fills the user's saved address/city/phone from `/api/account/me`; `ProtectedRoute.tsx` neither preserves `state={{ from: location }}` for post-login redirect nor supports `allowedRoles` (`UserDto` omits `roles`).
- **Steps to Reproduce:** Inspect each cited React page and compare with `TechStore.Api` controllers/DTOs.
- **Expected Behavior:** Sort works across all product views (or is supported in backend category/search endpoints); sellers can edit listings; review pagination and rejected notices work; `"Rejected"` orders show a red `"Rejected"` badge; checkout pre-fills saved profile details; `ProtectedRoute` preserves return URLs and enforces roles.
- **Actual Behavior:** Misleading UI controls, unreachable status notices, inaccurate order badges, and missing edit capabilities.
- **Evidence:** `OrdersPage.tsx:71` (`statusConfig[order.orderStatus] ?? statusConfig['Pending']`), `ProductsPage.tsx:36–40`.
- **Business Impact:** Frustrating UX gaps across browsing, checkout, order tracking, reviews, and seller management.
- **Recommended Solution:** Add `roles` to `UserDto` + `ProtectedRoute`, pre-fill `CheckoutPage` via `authService.getProfile()`, add `"Rejected"` to `statusConfig`, fix the rejected-review condition, add review page controls, wire `PUT /sellers/products/{id}`, and support `sortBy`/`sortDesc` on category/search queries.
- **Estimated Complexity:** Medium (1 day)

---

## FE-009 — MVC Frontend Script & View Bugs (Missing jQuery on Checkout `ReferenceError`, Dropped `TempData` Alerts, Broken Links & TinyMCE 6 Plugin Error)

- **Issue ID:** `FE-009`
- **Title:** Missing jQuery in `_Customer.cshtml` Throws `ReferenceError` on Checkout, Silently Dropped `TempData` Alerts, Broken Privacy/Placeholder Links & TinyMCE 6 Error
- **Category:** Frontend (`MVC Razor Views & Client-Side Scripts`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` MVC Layouts & Views
- **Exact File Path:** `TechStore/Views/Shared/_Customer.cshtml`, `Areas/Customer/Views/Cart/Summary.cshtml`, `Views/Shared/_Toaster.cshtml`, `Views/Shared/_Layout.cshtml`, `Views/Shared/_LoginPartial.cshtml`, `Areas/Admin/Views/Product/Create.cshtml`, `Areas/Admin/Views/Category/Create.cshtml`
- **Line Numbers:** `_Customer.cshtml:241–243`; `Cart/Summary.cshtml:233`; `_Layout.cshtml:164`; `_LoginPartial.cshtml:16`; `Product/Create.cshtml:86`; `Category/Create.cshtml:66`
- **Description:**
  1. `_Customer.cshtml` never loads `jquery.min.js`, so `Cart/Summary.cshtml:233` (`_ValidationScriptsPartial`) throws `Uncaught ReferenceError: jQuery is not defined` and client-side checkout validation never runs.
  2. `_Customer.cshtml` never renders `_Toaster` (and `_Toaster.cshtml` ignores `TempData["error"]`, `TempData["Error"]`, and `TempData["success"]`), silently dropping all payment/stock/cancellation error and success messages set in `CartController` (`lines 82, 102, 113`) and `HomeController` (`line 54`)!
  3. Broken links/assets: `_Layout.cshtml:164` (`Customer/Home/Privacy` -> **404**), `Admin/Product/Create.cshtml:86` (`~/img/upload-placeholder.png` -> **404**), `Admin/Category/Create.cshtml:66` (TinyMCE 6 removed `textcolor` plugin -> **404 console error**), and `_LoginPartial.cshtml:16` (`area = ""` logout return URL resolves to `null`).
  4. `CartController.OrderConfirmation` (`lines 87–107`) renders `"Thank you... Your order has been received"` even when payment confirmation failed!
- **Steps to Reproduce:** Inspect `_Customer.cshtml:241–243` + `Cart/Summary.cshtml:233`, `_Toaster.cshtml`, `Product/Create.cshtml:86` vs `wwwroot/img/`, and `Category/Create.cshtml:66`.
- **Expected Behavior:** Load jQuery before validation scripts (or use native validation), display all `TempData` error/success notifications in `_Customer.cshtml`, fix broken asset/route references, and verify `orderHeader.PaymentStatus == SD.Approve` before showing order confirmation success.
- **Actual Behavior:** Console `ReferenceError` on checkout, invisible payment/stock error messages, and 404 assets/links.
- **Evidence:** `_Customer.cshtml` script tags (Bootstrap bundle + `customer/js/scripts.js` only; no jQuery) vs `_ValidationScriptsPartial.cshtml:1-2`.
- **Business Impact:** Customers receive zero visual feedback when checkout, payment, or add-to-cart fails in the MVC storefront.
- **Recommended Solution:** Load `jquery.min.js` + `toastr` in `_Customer.cshtml`, extend `_Toaster.cshtml` to render `error`/`Error`/`success` keys, remove `textcolor` from TinyMCE 6 init, supply a valid placeholder SVG/image, and fix Privacy/Logout routes.
- **Estimated Complexity:** Low–Medium (2–3 hours)

---

## UX-002 — Mobile Responsive Breakages (`56px` Crushed Catalog Column on `/products`, Squeezed 2-Col Grids & `100vh; overflow: hidden` Clipping)

- **Issue ID:** `UX-002`
- **Title:** Mobile Responsive Breakages: Opening Filters on `/products` (`375px`) Crushes Product Grid to `56px` Wide, Unresponsive 2-Col Grids & `100vh; overflow: hidden` Clipping
- **Category:** UI/UX (`Responsive & Mobile Design`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100% — Verified live at `375x812` in browser)
- **Affected Component:** `TechStore.React` (`ProductsPage.tsx`, `RegisterPage.tsx`, `AccountPage.tsx`, `Navbar.tsx`) & `TechStore` MVC (`VerifyOTP.cshtml`, `ForgotPassword.cshtml`, `ResetPassword.cshtml`)
- **Exact File Path:** `TechStore.React/src/pages/Products/ProductsPage.tsx`, `RegisterPage.tsx`, `AccountPage.tsx`, `Navbar.tsx`, `TechStore/Areas/Identity/Pages/Account/VerifyOTP.cshtml`
- **Line Numbers:** `ProductsPage.tsx:103–105`; `RegisterPage.tsx:170`; `AccountPage.tsx:131`; `Navbar.tsx:85–91`; `VerifyOTP.cshtml:27, 32`
- **Description:**
  1. **Live-Verified Mobile Filter Crush (`ProductsPage.tsx:103–105`):** Inside `<div className="flex gap-8">` (`flex-row`), clicking the mobile `"Filters"` toggle sets `<aside className="shrink-0 w-60 ... block">` (`240px`). On a `375px` mobile screen (`328px` inner width), `240px + 32px gap` leaves just **`56px`** horizontally for the entire product grid column!
  2. **Squeezed Mobile Form Grids & Truncated Search (`RegisterPage.tsx:170`, `AccountPage.tsx:131`, `Navbar.tsx:85`):** `grid-cols-2` without `grid-cols-1 sm:grid-cols-2` squeezes `City`/`Address` inputs to `125px` wide on `375px` screens, and the mobile navbar search placeholder truncates mid-word to `"Search produc"` (see host-verified screenshot `PROJECT_AUDIT/evidence/screenshots/react-mobile-register-and-navbar.png`).
  3. **Viewport Clipping (`VerifyOTP.cshtml:27, 32`, `ForgotPassword.cshtml:21`, `ResetPassword.cshtml:22`):** `height: 100vh; overflow: hidden;` clips form buttons on short/landscape mobile screens or at 200% browser zoom (WCAG 1.4.10 violation).
- **Steps to Reproduce:** Resize `/products` to `375x812` and click `"Filters"`, inspect `PROJECT_AUDIT/evidence/screenshots/react-mobile-register-and-navbar.png`, and inspect `VerifyOTP.cshtml:27, 32`.
- **Expected Behavior:** Stack `<div className="flex flex-col sm:flex-row gap-8">` with `w-full sm:w-60` (or slide-over mobile filter drawer), use `grid-cols-1 sm:grid-cols-2` on form rows, shorten mobile search placeholder to `"Search..."`, and replace `height: 100vh; overflow: hidden` with `min-height: 100dvh; overflow-y: auto`.
- **Actual Behavior:** Crushed `56px` catalog column on mobile when filtering, cramped inputs, truncated placeholder text, and clipped auth cards on small/zoomed viewports.
- **Evidence:** Host-verified screenshot `PROJECT_AUDIT/evidence/screenshots/react-mobile-register-and-navbar.png` and live DOM measurements in `database-and-browser-audit-log.md`.
- **Business Impact:** Unusable mobile filtering and degraded mobile form completion rates.
- **Recommended Solution:** Apply `flex-col sm:flex-row` + `w-full sm:w-60` in `ProductsPage.tsx:103–104`, `grid-cols-1 sm:grid-cols-2` in `RegisterPage`/`AccountPage`, and `min-height: 100dvh` without `overflow: hidden` in Identity pages.
- **Estimated Complexity:** Low (1–2 hours)

---

## UX-003 — Global `.text-start` RTL Override & Mojibake in `site.css`, Dead UI Controls, Missing Admin Logout & Green `"Out of stock"` Badge

- **Issue ID:** `UX-003`
- **Title:** Global `.text-start { text-align: right !important; }` RTL Override & Mojibake in `site.css`, Dead MVC Controls, Missing Admin Logout & Green `"Out of stock"` Badge
- **Category:** UI/UX (`Visual Consistency, Navigation & Affordance`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` (`site.css`, `_Dashboard.cshtml`, `_Customer.cshtml`, Admin Views) & `TechStore.React` (`ProductDetailsPage.tsx`, `ProductCard.tsx`, `RootLayout.tsx`, `Navbar.tsx`)
- **Exact File Path:** `TechStore/wwwroot/css/site.css`, `TechStore/Views/Shared/_Dashboard.cshtml`, `TechStore/Areas/Admin/Views/Order/Index.cshtml`, `TechStore.React/src/pages/ProductDetails/ProductDetailsPage.tsx`, `ProductCard.tsx`, `RootLayout.tsx`
- **Line Numbers:** `site.css:309–311, 534–552`; `_Dashboard.cshtml:192, 220`; `Admin/Order/Index.cshtml:15–19`; `ProductDetailsPage.tsx:163, 200–214`; `ProductCard.tsx:20–28`; `RootLayout.tsx:37–50`
- **Description:**
  1. `site.css:309–311` overrides Bootstrap's `.text-start` with `text-align: right !important;` and places `.password-toggle-icon` on `left: 15px` (`line 536`) inside an LTR English UI (`<html lang="en">`), misaligning text and colliding with LTR input text; `site.css`, `HomeController.cs`, and `OrderController.cs` also contain corrupted `?????` mojibake comments.
  2. **Dead Controls & Missing Admin Logout:** `_Dashboard.cshtml` has **no Logout button anywhere**, a fake `"15"` notification bell (`href="#"`), dead `All`/`In Progress`/`Delivered` filter buttons on `Admin/Order/Index.cshtml:15–19`, dead social/footer `href="#"` links in `_Customer.cshtml`, dead social login `href="#"` anchors in `Login.cshtml:82–84`, and editable-looking `ShippingDate`/`PaymentStatus` inputs on `Admin/Order/Details.cshtml:80, 84` (`1/1/0001` default date) plus live `@item.Product.Price` instead of historical `@item.Price` (`line 118`).
  3. **React Affordance Bugs:** `ProductDetailsPage.tsx:163` renders `"Out of stock"` inside a **green** badge (`text-green-600 bg-green-50`) while the disabled `"Add to Cart"` button lacks disabled visual styling (`lines 200–214`); `ProductCard` wishlist heart never shows active/filled state or toggles off; `Navbar` lacks a `"Products"`/`"Shop"` nav link; `RootLayout.tsx:37–50` and `App.tsx:114` use full-reload `<a href>` instead of `<Link to>`.
- **Steps to Reproduce:** Inspect each cited CSS rule, Razor view, and React component.
- **Expected Behavior:** Proper LTR alignment, working or removed filter/social controls, visible Admin Logout button, historical `@item.Price` on order details, red/gray `"Out of stock"` states, `<Link to>` SPA routing, and stateful wishlist toggles.
- **Actual Behavior:** Misaligned LTR text, dead UI buttons that perform no action, no Admin logout, and green `"Out of stock"` badges.
- **Evidence:** `site.css:309-311` (`.text-start { text-align: right !important; }`) & `ProductDetailsPage.tsx:163` (`text-green-600 bg-green-50`).
- **Business Impact:** Confusing user journeys, inability for Admins to log out cleanly from the dashboard, and misleading stock/order displays.
- **Recommended Solution:** Remove RTL overrides in `site.css`, add a Logout POST form to `_Dashboard.cshtml`, wire or remove dead filter/social buttons, use `@item.Price` on `Admin/Order/Details.cshtml:118`, style out-of-stock states in red/gray, convert `<a href>` to `<Link to>`, and sync wishlisted IDs in React.
- **Estimated Complexity:** Medium (4 hours)

---

## DB-003 — Missing Composite/Filtered Indexes & Missing SQL `CHECK` Constraints

- **Issue ID:** `DB-003`
- **Title:** Missing Composite & Filtered Indexes (`OrderHeaders` Expiry/`SessionId`, Unique `ShoppingCarts(UserId, ProductId)`, `Products(IsApproved, CategoryId)`) & Missing `CHECK` Constraints
- **Category:** Database (`Indexing & Schema Constraints`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.DataAccess` (`ApplicationDbContext`)
- **Exact File Path:** `TechStore.DataAccess/Data/ApplicationDbContext.cs`
- **Line Numbers:** `31–109`
- **Description:**
  1. **Missing Indexes on High-Frequency Queries:**
     - `OrderHeaders`: `StockReservationCleanupService` runs every 5 minutes querying `WHERE StockReservationStatus = 'Reserved' AND StockReservationExpiresAt <= @now` (`CartService.cs:451–452`) with **no index**, forcing full table scans. `SessionId` also lacks an index (needed for Stripe webhooks).
     - `ShoppingCarts`: Has two non-unique single-column indexes instead of a unique composite index `(ApplicationUserId, ProductId)`.
     - `Products`: Missing composite index `(IsApproved, CategoryId)` for storefront catalog queries.
     - `SellerProfiles`: Missing index on `Status` (`GetApplicationsAsync`).
  2. **Missing Database `CHECK` Constraints:** No SQL `CHECK` constraints enforce `Products.Price > 0`, `Products.StockQuantity >= 0`, `ShoppingCarts.Count > 0`, `ProductReviews.Rating BETWEEN 1 AND 5`, or `Coupons.DiscountValue > 0`.
- **Steps to Reproduce:** Inspect `ApplicationDbContext.cs:31–109` and `ApplicationDbContextModelSnapshot.cs`.
- **Expected Behavior:** Filtered/composite indexes aligned with query predicates and relational `HasCheckConstraint` rules guarding financial/inventory invariants.
- **Actual Behavior:** Table scans on background reservation cleanup and catalog filtering, and reliance solely on application code for non-negative stock/price invariants.
- **Evidence:** `ApplicationDbContext.cs:31–109`.
- **Business Impact:** Degraded query scalability and lack of database-level defense-in-depth against negative inventory or invalid prices.
- **Recommended Solution:** Add composite/filtered indexes and `ToTable(t => t.HasCheckConstraint(...))` rules in `ApplicationDbContext` via a new EF Core migration.
- **Estimated Complexity:** Low (2 hours)

---

## PERF-002 — Zero Route Code Splitting (`418.03 kB` Single JS Chunk), Unmemoized React Contexts, Full `CartDrawer` Skeleton Flash & Unused Dependencies

- **Issue ID:** `PERF-002`
- **Title:** Zero Route Code Splitting (`418.03 kB` Single JS Bundle), Unmemoized React Contexts, Full `CartDrawer` Skeleton Flash on `+/-` Click & Unused npm Packages
- **Category:** Performance (`Frontend Bundle & Rendering Performance`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100% — Measured via `npx vite build`)
- **Affected Component:** `TechStore.React` (`App.tsx`, `AuthContext.tsx`, `CartContext.tsx`, `CartDrawer.tsx`, `package.json`)
- **Exact File Path:** `TechStore.React/src/App.tsx`, `src/context/AuthContext.tsx`, `src/context/CartContext.tsx`, `src/components/CartDrawer.tsx`, `TechStore.React/package.json`
- **Line Numbers:** `App.tsx:9–19`; `AuthContext.tsx:66`; `CartContext.tsx:39, 64–107`; `CartDrawer.tsx:57–68`; `package.json:13, 16`
- **Description:**
  1. **Measured Single-Chunk Bundle:** `npx vite build` produces a single monolithic JS chunk of **`418.03 kB` (`126.52 kB` gzip)** because `App.tsx:9–19` eagerly imports all 11 route pages instead of `React.lazy()`.
  2. **Unmemoized Contexts & Re-Renders:** `AuthContext` and `CartContext` pass unmemoized inline value objects; opening/closing `CartDrawer` re-renders every `ProductCard` on the page.
  3. **Full Skeleton Flash on Every Cart `+/-` Click (`CartContext.tsx:39, 64–89`):** Incrementing or decrementing an item calls `fetchCart()`, which sets `setIsLoading(true)` and unmounts all items in `CartDrawer` into gray skeleton placeholders on every single click (destroying scroll position and button focus)!
  4. **Unused Dependencies:** `@headlessui/react` (`^2.2.10`) and `clsx` (`^2.1.1`) are listed in `dependencies` (`package.json:13, 16`) without being imported anywhere (though `@headlessui/react` should be used to fix `A11Y-001`!).
- **Steps to Reproduce:** Run `npx vite build` (output in `PROJECT_AUDIT/evidence/test-outputs/raw-build-test-audit-output.md` Section 3) and inspect `App.tsx:9–19` and `CartContext.tsx:39, 64–89`.
- **Expected Behavior:** Route-based `React.lazy()` splitting, `useMemo`/`useCallback` on Context providers, optimistic or background (`silent`) cart refreshes without replacing the drawer with skeletons, and zero dead dependencies.
- **Actual Behavior:** `418 kB` initial JS payload, avoidable full-tree re-renders, and jarring skeleton flashes on every quantity adjustment.
- **Evidence:** Measured `vite build` output: `assets/index-szfqcicv.js 418.03 kB │ gzip: 126.52 kB`.
- **Business Impact:** Slower First Contentful Paint / Time to Interactive on mobile networks and laggy cart quantity interactions.
- **Recommended Solution:** Lazy-load routes with `React.lazy` + `<Suspense>`, memoize context provider values, add a `fetchCart({ background: true })` mode that skips `setIsLoading(true)` on incremental mutations, and either adopt `@headlessui/react` for accessible modals/menus or remove unused packages.
- **Estimated Complexity:** Low–Medium (2–3 hours)

---

## PERF-003 — Uninvalidated `DashboardService` Cache, Sequential Multi-Query Round-Trips & Uncompressed `>1.1 MB` Static Images

- **Issue ID:** `PERF-003`
- **Title:** Uninvalidated `DashboardService` Sliding Cache, Multi-Query Round-Trips in `ProductReviewService`/`SearchProductsAsync`, and Uncompressed `>1.1 MB` Static Images
- **Category:** Performance (`Caching, Query Round-Trips & Static Assets`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.Services` (`DashboardService`, `ProductReviewService`, `ProductService`) & `TechStore/wwwroot/img`
- **Exact File Path:** `TechStore.Services/Implementation/DashboardService.cs`, `ProductReviewService.cs`, `ProductService.cs`, `TechStore/wwwroot/img/`
- **Line Numbers:** `DashboardService.cs:49–52`; `ProductReviewService.cs:18–28`; `ProductService.cs:48–74`
- **Description:**
  1. `DashboardService` caches `"dashboard_stats"` with `SlidingExpiration = 60s` (`line 51`) and no `AbsoluteExpirationRelativeToNow` or invalidation on order/product creation — frequent dashboard refreshes can keep stale stats alive indefinitely!
  2. `ProductReviewService.GetApprovedAsync` (`lines 20–27`) executes 3 sequential SQL round-trips (`CountAsync`, `AverageAsync`, `ToListAsync`), and `ProductService.SearchProductsAsync` (`lines 48–74`) executes 3 sequential SQL round-trips (`FREETEXTTABLE COUNT`, `FREETEXTTABLE Paged IDs`, `SELECT Products`).
  3. Static images committed in `TechStore/wwwroot/img/` include uncompressed raster files (`photo4.jpg` = `1,145,510` bytes, `auth_bg_v2.png` = `851,596` bytes, `photo1.png` = `662,169` bytes), plus `15+ MB` of unminified AdminLTE `.css` and `.map` files in `wwwroot/css/`.
- **Steps to Reproduce:** Inspect `DashboardService.cs:49–52`, `ProductReviewService.cs:20–27`, and file sizes in `TechStore/wwwroot/img/`.
- **Expected Behavior:** Use `AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60)` on dashboard stats, combine count+average into a single aggregate query, and compress static hero/auth images to `< 150 kB` WebP with `loading="lazy"`.
- **Actual Behavior:** Indefinitely extendable stale sliding cache, extra SQL round-trips, and multi-megabyte static image payloads.
- **Evidence:** `DashboardService.cs:51` (`SlidingExpiration = TimeSpan.FromSeconds(60)`) and measured `wwwroot/img/photo4.jpg` (`1.15 MB`).
- **Business Impact:** Stale admin KPIs and slow initial page loads on login/register backgrounds.
- **Recommended Solution:** Replace `SlidingExpiration` with `AbsoluteExpirationRelativeToNow`, combine review count + average in one `.GroupBy(_ => 1)` query, convert `auth_bg_v2.png` to WebP, and prune unused AdminLTE demo images (`photo1-4`).
- **Estimated Complexity:** Low (2 hours)

---

## DEVOPS-001 — Empty `.github/workflows` Directory (Zero CI/CD), No Containerization & Missing Health Checks

- **Issue ID:** `DEVOPS-001`
- **Title:** Empty `.github/workflows` Directory (Zero CI/CD Pipeline) and Complete Absence of `Dockerfile`, `docker-compose.yml`, and Health-Check Endpoints
- **Category:** DevOps & Infrastructure (`CI/CD, Containers & Operational Readiness`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** Repository Infrastructure (`.github/workflows/`, `TechStore`, `TechStore.Api`, `TechStore.React`)
- **Exact File Path:** `.github/workflows/` (empty directory), `TechStore/Program.cs`, `TechStore.Api/Program.cs`
- **Line Numbers:** Solution-wide
- **Description:**
  1. `.github/workflows` exists as an **empty directory** with zero workflow YAML files — no automated `dotnet build`, `dotnet test`, `dotnet list package --vulnerable`, `npm ci && npm run lint && npm run build`, or migration verification runs on pull requests or pushes (directly enabling `QA-001`, `FE-001`, and `BE-004` to enter the codebase).
  2. No `Dockerfile`, `.dockerignore`, or `docker-compose.yml` exists to orchestrate SQL Server (with Full-Text Search enabled!), `TechStore.Api`, `TechStore.React`, and `TechStore` reproducibly.
  3. Neither `TechStore` nor `TechStore.Api` registers `AddHealthChecks()` / `MapHealthChecks("/health")` for load-balancer liveness/readiness probes.
- **Steps to Reproduce:** Inspect `.github/workflows` (`0` files) and search repository for `Dockerfile` or `AddHealthChecks` (`0` matches).
- **Expected Behavior:** Automated GitHub Actions CI gating every PR on `.NET` build + relational test suite + vulnerability audit + React typecheck/lint/build, `docker-compose.yml` with SQL Server Developer/Express-Advanced, and `/health/live` + `/health/ready` endpoints.
- **Actual Behavior:** Manual local-only builds/deployments (`publish_output*`), zero automated CI gates, no containers, and no health probes.
- **Evidence:** Empty `d:\Projects\MVC\TechStore\.github\workflows` directory.
- **Business Impact:** High deployment failure risk, environment drift (such as LocalDB missing Full-Text Search), and zero automated regression gating.
- **Recommended Solution:** Add `.github/workflows/ci.yml`, `docker-compose.yml` + multi-stage `Dockerfile`s, and `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` endpoints on both web hosts.
- **Estimated Complexity:** Medium (4–6 hours)

---

## DEVOPS-002 — Missing `<UserSecretsId>`, Pre-Release `Stripe.net 51.1.0-beta.1` SDK, Dev Packages in Production, HTTP Publish Profile & `215 MB+` Workspace Artifacts

- **Issue ID:** `DEVOPS-002`
- **Title:** Missing `<UserSecretsId>`, Pre-Release `Stripe.net 51.1.0-beta.1` SDK, Dev Packages in Production, HTTP Publish Target (`site67280.pubxml`), and `215 MB+` Root Publish Zips
- **Category:** DevOps & Release Engineering (`Packaging, Secrets & Release Safety`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.csproj`, `TechStore.Api.csproj`, `TechStore.Services.csproj`, `site67280.pubxml`, `TechStore.sln`, `README.md`
- **Exact File Path:** `TechStore/TechStore.csproj`, `TechStore.Api/TechStore.Api.csproj`, `TechStore.Services/TechStore.Services.csproj`, `TechStore/Properties/PublishProfiles/site67280.pubxml`, `README.md`
- **Line Numbers:** `TechStore.csproj:14–21`; `TechStore.Api.csproj:18`; `TechStore.Services.csproj:11`; `site67280.pubxml:6, 17`
- **Description:**
  1. Neither `TechStore.csproj` nor `TechStore.Api.csproj` defines `<UserSecretsId>` (verified via `dotnet user-secrets list` error), pushing developers to edit tracked `appsettings.json` directly.
  2. All three Stripe-referencing projects depend on **pre-release beta package `Stripe.net` `51.1.0-beta.1`** for real financial charges and refunds.
  3. `TechStore.csproj` ships `Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation` and `Microsoft.VisualStudio.Web.CodeGeneration.Design` (missing `<PrivateAssets>all</PrivateAssets>`) into production publish outputs.
  4. `site67280.pubxml` configures plaintext `<SiteUrlToLaunchAfterPublish>http://mytechstore.runasp.net/</SiteUrlToLaunchAfterPublish>` and `<_SavePWD>True</_SavePWD>`.
  5. Over **`215 MB`** of manual publish archives/folders (`publish_output_latest.zip` `139 MB`, `publish_output_new_v2.zip` `76 MB`, plus 4 `publish_output*` directories) sit in the workspace root, while `TechStore.React` and `TechStore.Api` are completely undocumented in root `README.md`.
- **Steps to Reproduce:** Inspect `.csproj` files, `site67280.pubxml`, `README.md`, and run `dotnet user-secrets list --project TechStore`.
- **Expected Behavior:** Pin stable GA `Stripe.net` release, initialize `dotnet user-secrets init` on both hosts, restrict RuntimeCompilation to `Condition="'$(Configuration)' == 'Debug'"` and CodeGeneration to `PrivateAssets="all"`, enforce HTTPS in publish profiles, clean local build zips, and document the full 8-module architecture in `README.md`.
- **Actual Behavior:** Beta payment SDK, missing User Secrets support, bloated publish outputs, plaintext HTTP launch URL, and outdated documentation.
- **Evidence:** `TechStore.csproj:21` (`Version="51.1.0-beta.1"`), `site67280.pubxml:6` (`http://mytechstore.runasp.net/`), and `dotnet user-secrets` output.
- **Business Impact:** Unexpected breaking SDK behavior in payment flows, bloated deployment artifacts, and developer onboarding friction.
- **Recommended Solution:** Pin latest stable `Stripe.net`, run `dotnet user-secrets init`, add `PrivateAssets="all"` / Debug conditions to dev-only NuGet packages, update `README.md`, and clean local `publish_output*` artifacts.
- **Estimated Complexity:** Low (2 hours)

---

## A11Y-002 — WCAG 2.1 AA Color Contrast Failures (`1.08:1` React `404`, `1.06:1` MVC Icon, `2.54:1` Badges) & Stripped `:focus` Outlines

- **Issue ID:** `A11Y-002`
- **Title:** WCAG 2.1 AA Color Contrast Failures (`1.08:1` React `404`, `1.06:1` MVC `MyOrders` Icon, `2.54:1` Badges) & Stripped `:focus` Outlines (`box-shadow: none`, `outline: none`)
- **Category:** Accessibility (`WCAG 2.1 Level AA — 1.4.3 Contrast Minimum, 1.4.11 Non-text Contrast, 2.4.7 Focus Visible`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100% — Verified both mathematically and live in browser)
- **Affected Component:** `TechStore.React` (`App.tsx`, `ProductDetailsPage.tsx`, `RootLayout.tsx`) & `TechStore` MVC (`Cart/Summary.cshtml`, `summary.css`, `site.css`, `Dashboard/Index.cshtml`, `Order/Details.cshtml`, `MyOrders.cshtml`)
- **Exact File Path:** `TechStore.React/src/App.tsx`, `ProductDetailsPage.tsx`, `TechStore/Areas/Customer/Views/Cart/Summary.cshtml`, `TechStore/wwwroot/css/summary.css`, `TechStore/Areas/Admin/Views/Dashboard/Index.cshtml`
- **Line Numbers:** `App.tsx:111`; `ProductDetailsPage.tsx:229, 254`; `Cart/Summary.cshtml:40–43`; `summary.css:89–92`; `Dashboard/Index.cshtml:142, 144`; `MyOrders.cshtml:40`
- **Description:**
  1. **Severe Contrast Failures (< 4.5:1 AA):**
     - `TechStore.React/src/App.tsx:111`: `"404"` uses `text-gray-100` (`#f3f4f6`) on `bg-gray-50` (`#f9fafb`) = **`1.08:1`** (live-verified almost invisible).
     - `TechStore/Areas/Customer/Views/Order/MyOrders.cshtml:40`: `.text-light` (`#f8f9fa`) on `#ffffff` = **`1.06:1`**.
     - `ProductDetailsPage.tsx:229, 254`: `text-gray-400` (`#9ca3af`) on `#ffffff` = **`2.54:1`**.
     - `Admin/Views/Dashboard/Index.cshtml:142, 144`: `#ffffff` text on `#10b981` (**`2.54:1`**) and `#f97316` (**`2.81:1`**).
     - `Admin/Views/Order/Details.cshtml:106, 149`: `.text-info` on `.bg-soft-info` (**`2.71:1`**) and `.btn-info.text-white` (**`3.02:1`**).
     - Footer/sidebar `.text-muted` (`#6c757d`) on `#0f172a` (`_Customer.cshtml:236`, `_Dashboard.cshtml:226`) = **`3.81:1`**.
  2. **Stripped Keyboard Focus Indicators (WCAG 2.4.7):** `Cart/Summary.cshtml:40–43` sets `.form-control:focus { box-shadow: none; border-color: #dee2e6; }`, `summary.css:89–92` sets `outline: none; border: none;`, and 20+ MVC inputs/buttons apply `.shadow-none` removing Bootstrap's focus ring.
- **Steps to Reproduce:** Visit `http://localhost:5173/does-not-exist` and inspect CSS rules at the cited file/line locations.
- **Expected Behavior:** Minimum `4.5:1` contrast for normal text (`3.0:1` for large text / UI graphics) and high-contrast `:focus-visible` outlines (`2px solid`) on all interactive controls.
- **Actual Behavior:** Near-invisible `1.08:1` headings/icons, unreadable low-contrast badges, and invisible keyboard focus states on checkout and admin forms.
- **Evidence:** Computed contrast ratios and live browser inspection of `/does-not-exist`.
- **Business Impact:** Low-vision users cannot read status badges, metadata, or 404 indicators, and keyboard users cannot track focus on checkout forms.
- **Recommended Solution:** Darken `text-gray-100` -> `text-gray-300`/`400` (decorative) or `text-gray-800` on `404`, replace `text-gray-400` with `text-gray-600`, use dark `#065f46`/`#7c2d12` text or darker `#047857`/`#c2410c` backgrounds on KPI cards, and replace `outline: none` / `.shadow-none` with clear `:focus-visible` outlines.
- **Estimated Complexity:** Low (2 hours)

---

## A11Y-003 — Missing `alt` Attributes on MVC Images, Invalid Nested `<main>` Landmarks in React, Missing Skip Links & Broken Heading Hierarchies

- **Issue ID:** `A11Y-003`
- **Title:** Missing `alt` Attributes on MVC Product/Order Images, Nested `<main>` Landmarks in React, Missing Skip Links & Missing `<h1>` Headings Across 10+ Pages
- **Category:** Accessibility (`WCAG 2.1 Level A/AA — 1.1.1 Non-text Content, 1.3.1 Info and Relationships, 2.4.1 Bypass Blocks`)
- **Severity:** `MEDIUM`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` MVC Views & `TechStore.React` (`RootLayout.tsx`, `SellerCenterPage.tsx`, `WishlistPage.tsx`, `App.tsx`)
- **Exact File Path:** `TechStore/Areas/Customer/Views/Cart/Index.cshtml`, `OrderConfirmation.cshtml`, `Customer/Views/Order/Details.cshtml`, `Admin/Views/Product/Create.cshtml`, `TechStore.React/src/layouts/RootLayout.tsx`, `SellerCenterPage.tsx`, `WishlistPage.tsx`
- **Line Numbers:** `Cart/Index.cshtml:141–144`; `OrderConfirmation.cshtml:103`; `Order/Details.cshtml:181`; `Product/Create.cshtml:82, 86`; `Product/Edit.cshtml:72`; `RootLayout.tsx:12`; `SellerCenterPage.tsx:63`; `WishlistPage.tsx:30`
- **Description:**
  1. **Missing `alt` Attributes (WCAG 1.1.1):** `<img>` elements in `Cart/Index.cshtml:141`, `OrderConfirmation.cshtml:103`, `Customer/Order/Details.cshtml:181`, `Admin/Product/Create.cshtml:82, 86`, and `Edit.cshtml:72` omit `alt` completely, causing screen readers to announce raw GUID filenames (`/Images/Products/0475e0ae-...webp`).
  2. **Invalid Nested `<main>` Landmarks:** `RootLayout.tsx:12` renders `<main>`, while `SellerCenterPage.tsx:63` and `WishlistPage.tsx:30` render a second nested `<main>` inside `<Outlet />` (invalid HTML5 landmark nesting); multiple `<nav>` elements (`Navbar.tsx:69` + `ProductDetailsPage.tsx:103`) also lack distinguishing `aria-label`s.
  3. **Missing Skip Links & Broken Heading Hierarchy:** Neither `RootLayout.tsx` nor MVC layouts provide a `"Skip to main content"` link (WCAG 2.4.1), and 10+ pages (React `404`, MVC `Cart/Index`, `Cart/Summary`, `Order/MyOrders`, `Order/Details`, `VerifyOTP`, `ForgotPassword*`, `ResetPassword*`, and mobile `<992px` `Login`/`Register`) have **no visible `<h1>`**.
- **Steps to Reproduce:** Inspect cited JSX/Razor templates and live accessibility tree findings in `database-and-browser-audit-log.md`.
- **Expected Behavior:** Meaningful `alt="@item.Product.Name"` (or `alt=""` for decorative graphics), exactly one `<main id="main-content">` per document with a skip link at top of `<body>`, labeled `<nav aria-label="...">` landmarks, and sequential `<h1>` -> `<h2>` -> `<h3>` hierarchy on every route.
- **Actual Behavior:** Screen readers read GUID image URLs, encounter nested `<main>` landmarks, have no skip-navigation link, and miss top-level page headings.
- **Evidence:** `RootLayout.tsx:12` (`<main>`) wrapping `SellerCenterPage.tsx:63` (`<main>`) and `Cart/Index.cshtml:141` (`<img src="@item.Product.Img" ...>` with no `alt`).
- **Business Impact:** Degraded screen-reader navigation and WCAG 2.1 Level A failures (`1.1.1`, `1.3.1`, `2.4.1`).
- **Recommended Solution:** Add `alt` attributes to all MVC images, change `<main>` to `<div>`/`<section>` in `SellerCenterPage` and `WishlistPage`, add a visually hidden-until-focused Skip to Content link in `RootLayout.tsx` and `_Customer.cshtml`/`_Dashboard.cshtml`, and normalize page `<h1>` headings.
- **Estimated Complexity:** Low (2–3 hours)
