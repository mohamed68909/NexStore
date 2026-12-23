# Critical Issues (`CRITICAL` — 11 Issues)

Every issue below represents a **confirmed** critical security vulnerability, major financial/data integrity failure, database migration blocker, or complete failure of a core business workflow. All secret/placeholder values are redacted (`[REDACTED]`).

---

## SEC-001 — Unauthenticated Full Account Takeover via Direct Password-Reset Token Redirect in `ForgotPassword`

- **Issue ID:** `SEC-001`
- **Title:** Unauthenticated Full Account Takeover via Direct Password-Reset Token Redirect in `ForgotPassword`
- **Category:** Security (`OWASP A07:2021 — Identification and Authentication Failures`)
- **Severity:** `CRITICAL`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` MVC Identity (`ForgotPassword` / `ResetPassword`)
- **Exact File Path:** `TechStore/Areas/Identity/Pages/Account/ForgotPassword.cshtml.cs`
- **Line Numbers:** `54–81` (specifically `73–77`)
- **Description:** Submitting any confirmed user's email address to `/Identity/Account/ForgotPassword` generates a valid ASP.NET Core Identity password-reset token and immediately returns it in an HTTP `302` redirect URL to `./ResetPassword`, completely bypassing email delivery and inbox ownership verification.
- **Technical Explanation:** Instead of emailing a callback URL via `_emailSender.SendEmailAsync(...)` and redirecting to `./ForgotPasswordConfirmation`, `ForgotPasswordModel.OnPostAsync()` encodes `GeneratePasswordResetTokenAsync(user)` with `WebEncoders.Base64UrlEncode` and executes `return RedirectToPage("./ResetPassword", new { code = code, email = Input.Email });`. Because `ForgotPasswordModel` is decorated with `[AllowAnonymous]` and lacks rate limiting, any unauthenticated requester who knows or guesses a user's email address (including the seeded administrator email in `appsettings.json:24`) can reset that account's password directly.
- **Steps to Reproduce:**
  1. Inspect `TechStore/Areas/Identity/Pages/Account/ForgotPassword.cshtml.cs` lines `73–77`.
  2. In an isolated local development test environment, open `/Identity/Account/ForgotPassword` and submit a confirmed test account's email address.
  3. Observe that the server immediately redirects the browser to `/Identity/Account/ResetPassword?code=...&email=...` pre-populated with a valid reset token, without requiring email access.
- **Expected Behavior:** Password reset tokens must only be delivered out-of-band to the verified email inbox via `_emailSender.SendEmailAsync`, and the HTTP response must uniformly redirect to `./ForgotPasswordConfirmation` regardless of whether the email exists.
- **Actual Behavior:** The live password reset token is returned directly in the `302 Location` header to the unauthenticated caller, and distinct error messages (`lines 61, 67`) also reveal whether an email exists or is unconfirmed.
- **Evidence:** `ForgotPassword.cshtml.cs:76-77`: `// Redirect directly to ResetPassword instead of sending email` / `return RedirectToPage("./ResetPassword", new { code = code, email = Input.Email });`.
- **Business Impact:** Total compromise of any customer, seller, or administrator account (`Admin` role), leading to full administrative takeover, financial refund abuse, and customer PII exfiltration.
- **Recommended Solution:** Remove the direct redirect to `./ResetPassword`. Construct an HTTPS callback URL pointing to `/Account/ResetPassword`, send it exclusively via `await _emailSender.SendEmailAsync(...)`, return `RedirectToPage("./ForgotPasswordConfirmation")` uniformly for all inputs (existing, non-existing, or unconfirmed), and decorate `ForgotPasswordModel` and `ResetPasswordModel` with `[EnableRateLimiting("AuthPolicy")]`.
- **Estimated Complexity:** Low (1–2 hours)

---

## SEC-002 — Unauthenticated Email Confirmation & OTP Verification Bypass via Public `RegisterConfirmation` Page

- **Issue ID:** `SEC-002`
- **Title:** Unauthenticated Email Confirmation & OTP Verification Bypass via Public `RegisterConfirmation` Page
- **Category:** Security (`OWASP A07:2021 — Identification and Authentication Failures`)
- **Severity:** `CRITICAL`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` MVC Identity (`RegisterConfirmation`)
- **Exact File Path:** `TechStore/Areas/Identity/Pages/Account/RegisterConfirmation.cshtml.cs`
- **Line Numbers:** `48–78` (specifically `64–75`), plus `RegisterConfirmation.cshtml:9–15`
- **Description:** Although registration enforces 6-digit email OTP verification (`/Identity/Account/VerifyOTP`), the scaffolded `/Identity/Account/RegisterConfirmation` page remains publicly accessible with `DisplayConfirmAccountLink = true` hardcoded, rendering a working email-confirmation link directly in HTML for any supplied email address.
- **Technical Explanation:** `RegisterConfirmationModel` (`[AllowAnonymous]`) looks up any user by `email` (`line 56`), sets `DisplayConfirmAccountLink = true` (`line 64`), generates a real token via `_userManager.GenerateEmailConfirmationTokenAsync(user)` (`line 68`), and renders `<a id="confirm-link" href="@Model.EmailConfirmationUrl">Click here to confirm your account</a>` in `RegisterConfirmation.cshtml:13`.
- **Steps to Reproduce:**
  1. Inspect `RegisterConfirmation.cshtml.cs` lines `64–75`.
  2. In an isolated local development environment, register a test user with an unverified email address, then navigate to `/Identity/Account/RegisterConfirmation?email=<test_email>` instead of entering the OTP.
  3. Observe that the page renders a live `ConfirmEmail` link that marks `EmailConfirmed = true` without OTP validation.
- **Expected Behavior:** Email ownership must only be confirmed via the time-bound OTP flow or a token delivered exclusively to the user's email address; `DisplayConfirmAccountLink` must never be enabled in application code.
- **Actual Behavior:** Any unauthenticated caller can confirm any unverified account without access to its email inbox.
- **Evidence:** `RegisterConfirmation.cshtml.cs:63-64`: `// Once you add a real email sender, you should remove this code that lets you confirm the account` / `DisplayConfirmAccountLink = true;`.
- **Business Impact:** Complete bypass of mandatory email verification (`RequireConfirmedAccount = true`), allowing registration with spoofed third-party email addresses and account squatting.
- **Recommended Solution:** Delete or disable `RegisterConfirmation.cshtml` / `.cshtml.cs` (redirecting to `./VerifyOTP`), or set `DisplayConfirmAccountLink = false` and remove token generation from `OnGetAsync`.
- **Estimated Complexity:** Low (< 1 hour)

---

## SEC-003 — Arbitrary Checkout Discount Injection via `OrderHeader.DiscountAmount` Overposting

- **Issue ID:** `SEC-003`
- **Title:** Arbitrary Checkout Discount Injection via `OrderHeader.DiscountAmount` Overposting
- **Category:** Security (`OWASP A01:2021 — Broken Access Control` / `A04:2021 — Insecure Design`)
- **Severity:** `CRITICAL`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` MVC Checkout (`CartController`) & Shared `CartService`
- **Exact File Path:** `TechStore/Areas/Customer/Controllers/CartController.cs` & `TechStore.Services/Implementation/CartService.cs`
- **Line Numbers:** `CartController.cs:60–78`; `CartService.cs:102–115, 146–152, 192–204`
- **Description:** `CartController.POSTSummary` binds the database entity `ShoppingCartVM.OrderHeader` directly from HTTP POST form data. When no coupon is active in session, `CartService.ApplyCoupon` returns early without resetting `vm.OrderHeader.DiscountAmount`, causing `CreateStripeSessionAsync` to create a real Stripe coupon for whatever `DiscountAmount` was bound on `OrderHeader`.
- **Technical Explanation:**
  1. `CartController.POSTSummary(ShoppingCartVM ShoppingCartVM)` accepts the full `OrderHeader` entity graph from form binding.
  2. `CartService.CalculateTotalPrice(vm)` (`line 146`) resets `vm.OrderHeader.TotalPrice`, **not** `vm.OrderHeader.DiscountAmount`.
  3. `CartService.ApplyCoupon(vm, vm.CouponCode)` (`lines 102–115`) calls `ValidateCoupon(code, vm.Subtotal)`. When `code` is `null` or empty (no session coupon), `ValidateCoupon` returns `IsValid = false`, and `line 108` (`if (!result.IsValid) return;`) exits **without zeroing `vm.OrderHeader.DiscountAmount` or `vm.OrderHeader.CouponCode`**.
  4. On `lines 192–204`, `if (vm.OrderHeader.DiscountAmount > 0)` dynamically creates a one-time Stripe coupon (`AmountOff = vm.OrderHeader.DiscountAmount * 100m`) and attaches it to the Stripe Checkout session, reducing the actual payment charged by Stripe while storing the full `TotalPrice` or manipulated fields on `OrderHeader`.
- **Steps to Reproduce:**
  1. Trace `CartController.cs:60` -> `CartService.cs:146–152` -> `CartService.cs:102–115` -> `CartService.cs:192–204`.
  2. Verify that `vm.OrderHeader` is never instantiated fresh inside `CreateStripeSessionAsync` and `vm.OrderHeader.DiscountAmount` is only assigned inside `ApplyCoupon` when `result.IsValid == true` (`line 113`).
- **Expected Behavior:** Checkout endpoints must bind only shipping fields (`Name`, `PhoneNumber`, `Address`, `City`) via a dedicated input DTO, instantiate a fresh `OrderHeader` server-side, and always initialize `DiscountAmount = 0m` and `CouponCode = null` prior to coupon evaluation.
- **Actual Behavior:** Any overposted `OrderHeader.DiscountAmount` survives validation when `CouponCode` is empty and is converted into a real Stripe discount coupon at checkout.
- **Evidence:** `CartService.cs:108` (`if (!result.IsValid) return;`) followed by `CartService.cs:192` (`if (vm.OrderHeader.DiscountAmount > 0)` -> `new Stripe.CouponService().Create(...)`).
- **Business Impact:** Direct financial loss — customers can purchase high-value inventory for near-zero payment while Stripe reports the discounted session as `"paid"`, automatically committing stock and approving the order.
- **Recommended Solution:** Replace `ShoppingCartVM` parameter binding in `POSTSummary` with a narrow `CheckoutAddressInputModel` (`Name`, `PhoneNumber`, `Address`, `City`), construct `new OrderHeader()` inside `CartService`, and explicitly reset `vm.DiscountAmount = 0; vm.OrderHeader.DiscountAmount = 0; vm.OrderHeader.CouponCode = null;` at the beginning of `ApplyCoupon`.
- **Estimated Complexity:** Low (1–2 hours)

---

## SEC-004 — Unprotected Production Payment Bypass (`CreateOrderWithoutPayment`) Active Without Environment Check

- **Issue ID:** `SEC-004`
- **Title:** Unprotected Production Payment Bypass (`CreateOrderWithoutPayment`) Active Without Environment Check
- **Category:** Security (`OWASP A04:2021 — Insecure Design` / `A05:2021 — Security Misconfiguration`)
- **Severity:** `CRITICAL`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` MVC Checkout (`CartController`) & `CartService`
- **Exact File Path:** `TechStore/Areas/Customer/Controllers/CartController.cs` & `TechStore.Services/Implementation/CartService.cs`
- **Line Numbers:** `CartController.cs:68–74`; `CartService.cs:370–415`; `TechStore/appsettings.json:12–15`
- **Description:** `CartController.POSTSummary` contains a "Dev bypass" branch that skips Stripe payment and immediately creates an `Approved` / `Paid` order whenever `stripe:publishablekey` is empty or starts with `"YOUR_"` or `"pk_test_XXXX"`, **without checking `IWebHostEnvironment.IsDevelopment()`**.
- **Technical Explanation:** Because `TechStore/appsettings.json:14` ships with `"publishablekey": "YOUR_STRIPE_PUBLISHABLE_KEY"`, any staging or production deployment where the environment variable is omitted, misspelled (e.g., `Stripe__PublishableKey` vs `stripe:publishablekey` case/section mismatch), or unloaded silently activates `CreateOrderWithoutPayment`, deducting real stock and marking `OrderStatus = SD.Approve` and `PaymentStatus = SD.Approve` (`CartService.cs:383–384`) with `SessionId = "DEV_BYPASS_..."`.
- **Steps to Reproduce:**
  1. Inspect `CartController.cs:68–74` and `TechStore/web.config:48` (`ASPNETCORE_ENVIRONMENT = Production`).
  2. Observe that even when `ASPNETCORE_ENVIRONMENT` is `Production`, if `stripe:publishablekey` retains its committed default `"YOUR_STRIPE_PUBLISHABLE_KEY"`, checkout bypasses Stripe completely and approves the order for free.
- **Expected Behavior:** Missing payment gateway configuration in non-development environments must fail closed (throwing a configuration error at startup or returning a `503` payment unavailable message), and development bypass helpers must check `IHostEnvironment.IsDevelopment()` both in the controller and inside `CartService`.
- **Actual Behavior:** Production deployments default to free order approval if `stripe:publishablekey` is not overridden.
- **Evidence:** `CartController.cs:69-71`: `if (string.IsNullOrEmpty(stripeKey) || stripeKey.StartsWith("YOUR_") || stripeKey.StartsWith("pk_test_XXXX")) { int orderId = _cartService.CreateOrderWithoutPayment(...); }`.
- **Business Impact:** Unauthenticated-payment fulfillment risk — 100% revenue loss on orders placed during any configuration drift in production.
- **Recommended Solution:** Guard `CreateOrderWithoutPayment` behind `_env.IsDevelopment()` AND an explicit `FeatureFlags:AllowDevPaymentBypass == true` setting; fail fast at startup in `Program.cs` when `!app.Environment.IsDevelopment()` and Stripe keys are missing or start with `"YOUR_"`.
- **Estimated Complexity:** Low (1 hour)

---

## SEC-005 — Hardcoded Valid-Length JWT Key & Seed Admin Credentials + Infinite Lockout-Ignoring Token Minting on `/api/auth/me`

- **Issue ID:** `SEC-005`
- **Title:** Hardcoded Valid-Length JWT Key & Seed Admin Credentials + Infinite Lockout-Ignoring Token Minting on `/api/auth/me`
- **Category:** Security (`OWASP A02:2021 — Cryptographic Failures` / `A07:2021 — Identification and Authentication Failures`)
- **Severity:** `CRITICAL`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.Api` (`Program.cs`, `AuthController`, `appsettings.json`), `TechStore` (`appsettings.json`), `TokenService`, `DbInitializer`
- **Exact File Path:** `TechStore.Api/Program.cs`, `TechStore.Api/appsettings.json`, `TechStore/appsettings.json`, `TechStore.Api/Controllers/AuthController.cs`, `TechStore.Services/Implementation/TokenService.cs`, `TechStore.DataAccess/DbInitializer/DbInitializer.cs`
- **Line Numbers:** `TechStore.Api/Program.cs:24–25, 63–75`; `TechStore.Api/appsettings.json:17, 29–30`; `TechStore/appsettings.json:24–25`; `AuthController.cs:188–207`; `TokenService.cs:24–53`; `DbInitializer.cs:59–82`
- **Description:**
  1. `TechStore.Api/appsettings.json:17` commits a non-null 41-byte placeholder signing key (`[REDACTED]`), defeating the null check in `Program.cs:24` (`builder.Configuration["Jwt:Key"] ?? throw ...`) and satisfying `HmacSha256`'s 32-byte key minimum.
  2. Both `appsettings.json` files and `DbInitializer.cs:59–60` contain valid default `Admin` credentials (`[REDACTED]`) that automatically create a confirmed `Admin` user on startup.
  3. `TokenService` issues 7-day stateless JWTs with zero revocation/security-stamp checks, and `GET /api/auth/me` (`AuthController.cs:188–207`) mints a brand-new 7-day JWT on every call **without checking `IsLockedOutAsync(user)`**, allowing banned/locked-out accounts to renew tokens forever.
- **Technical Explanation:** Because `Jwt:Key` in `appsettings.json` is 41 ASCII bytes long, any deployment that forgets to set `Jwt__Key` boots without error and trusts tokens signed with the public placeholder string in source control. Furthermore, `JwtBearerOptions` never checks `SecurityStamp` on token validation, and `AuthController.Me` (`line 205`) unconditionally returns `Token = _tokenService.CreateToken(user, roles)` without verifying lockout or email confirmation state.
- **Steps to Reproduce:**
  1. Inspect `TechStore.Api/Program.cs:24–25` alongside `TechStore.Api/appsettings.json:17` (41-character non-null string).
  2. Inspect `TechStore.DataAccess/DbInitializer/DbInitializer.cs:59–82` and `TechStore/appsettings.json:23–26`.
  3. Inspect `TechStore.Api/Controllers/AuthController.cs:188–207` and verify `IsLockedOutAsync` is never called before `_tokenService.CreateToken(user, roles)`.
- **Expected Behavior:** `appsettings.json` must contain empty strings for secrets/passwords; startup validation must reject empty/placeholder keys or keys `< 32` bytes; access tokens should be short-lived (15 min) with revocable refresh tokens; `GET /api/auth/me` must not mint new JWTs and must reject locked-out accounts.
- **Actual Behavior:** Publicly visible default keys/passwords pass startup checks, and locked-out API users can perpetually mint new 7-day JWTs via `/api/auth/me`.
- **Evidence:** `Program.cs:24` (`var jwtKey = builder.Configuration["Jwt:Key"] ?? throw ...`), `AuthController.cs:205` (`Token = _tokenService.CreateToken(user, roles)`).
- **Business Impact:** Offline forgery of `Admin` bearer tokens if `Jwt:Key` is not overridden in production, compromise of default seeded Admin accounts, and inability to revoke access for banned users or compromised tokens.
- **Recommended Solution:** Clear secrets in `appsettings.json`, initialize `dotnet user-secrets` for local dev, enforce startup entropy/placeholder checks in `Program.cs`, remove token minting from `GET /api/auth/me`, implement refresh-token rotation + `SecurityStamp` validation, and require admin password rotation or explicit environment-supplied bootstrap credentials.
- **Estimated Complexity:** Medium (4–6 hours)

---

## SEC-006 — Arbitrary File Deletion via Unsanitized `Product.Img` Path & Unbounded Image Decompression Bomb DoS

- **Issue ID:** `SEC-006`
- **Title:** Arbitrary File Deletion via Unsanitized `Product.Img` Path & Unbounded Image Decompression Bomb DoS
- **Category:** Security (`OWASP A01:2021 — Broken Access Control` / `A04:2021 — Insecure Design`)
- **Severity:** `CRITICAL`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.Services` (`ProductService`), `TechStore` Admin (`ProductController`), `TechStore.Api` (`SellersController`)
- **Exact File Path:** `TechStore.Services/Implementation/ProductService.cs`
- **Line Numbers:** `191–202`, `215–252`
- **Description:**
  1. **Arbitrary File Deletion:** `ProductService.UpdateProduct` passes form-bound `productVM.Product.Img` (from hidden `<input asp-for="Product.Img" />` in `Edit.cshtml:13`) directly to `DeleteOldImage(string? imgPath)`, which calls `File.Delete(Path.Combine(_imageUploadSettings.WebRootPath, imgPath.TrimStart('/')))` with zero path canonicalization or directory containment check.
  2. **Image Decompression Bomb ("Pixel Flood" OOM):** `ProcessAndSaveImage` calls `SKBitmap.Decode(codec)` (`line 225`) on uploaded seller/admin images **before** checking `codec.Info.Width` and `codec.Info.Height`. A tiny compressed PNG/WebP (< 50 KB, well under the 5 MB byte limit in `SellersController.cs:84`) with huge pixel dimensions (e.g., `30000 x 30000`) allocates ~3.6 GB of unmanaged memory per request.
- **Technical Explanation:** In `UpdateProduct`, `productVM.Product` is bound directly from the HTTP form rather than loaded from the database (`[ValidateNever]` skips validation, NOT model binding). `TrimStart('/')` does not strip `\` or `..` segments, so `Path.Combine` resolves parent traversal paths outside `Images/Products` and deletes any file writable by the application process. Meanwhile, in `ProcessAndSaveImage`, `SKCodec.Create(fileStream)` already parses image header dimensions without allocating pixel buffers, yet `codec.Info` is never checked prior to `SKBitmap.Decode(codec)`.
- **Steps to Reproduce:**
  1. Inspect `ProductService.cs:196–197` (`DeleteOldImage(productVM.Product.Img)`) and `lines 247–252` (`Path.Combine(_imageUploadSettings.WebRootPath, imgPath.TrimStart('/'))` -> `File.Delete(oldPath)`).
  2. Compare with `UpdateSellerProduct` (`lines 123, 145`), which reads `product` from DB, versus `UpdateProduct`, which trusts form-bound `productVM.Product.Img` (and also overwrites `SellerProfileId` / `IsApproved` on `Product`).
  3. Inspect `ProductService.cs:222–226` and confirm `codec.Info.Width` / `Height` are not validated before `SKBitmap.Decode(codec)`.
- **Expected Behavior:** Old image paths must be retrieved exclusively from the database entity, canonicalized via `Path.GetFullPath`, and verified to reside strictly inside `Path.GetFullPath(uploadsDir)` with a `.webp`/`.jpg`/`.png` extension; image dimensions (`Width <= 4096`, `Height <= 4096`, total pixels `<= 16_000_000`) and allowed `SKEncodedImageFormat` must be enforced on `codec.Info` before decoding.
- **Actual Behavior:** Untrusted form paths are passed to `File.Delete` without containment checks, and arbitrary pixel dimensions are decoded into memory unconditionally.
- **Evidence:** `ProductService.cs:250-251`: `var oldPath = Path.Combine(_imageUploadSettings.WebRootPath, imgPath.TrimStart('/')); if (File.Exists(oldPath)) File.Delete(oldPath);`.
- **Business Impact:** Deletion of critical application files (`appsettings.json`, uploaded catalog media, writable application artifacts) and trivial out-of-memory (OOM) denial of service by any authenticated seller.
- **Recommended Solution:** Load the existing `Product` from the database in `UpdateProduct`, enforce `Path.GetFullPath` prefix containment under `Images/Products` inside `DeleteOldImage`, check `codec.Info.Width`/`Height` and `EncodedFormat` before `SKBitmap.Decode`, and clamp `Math.Max(1, newHeight)` during aspect-ratio scaling (`line 230`).
- **Estimated Complexity:** Low (2 hours)

---

## BE-001 — Broken Payment & Order Cancellation Lifecycle (Missing Webhooks, Cart Data Loss, `PaymentDate` Overwrite, Payable Cancelled Sessions & Auto-Refund of Shipped Orders)

- **Issue ID:** `BE-001`
- **Title:** Broken Payment & Order Cancellation Lifecycle (Missing Webhooks, Cart Data Loss, `PaymentDate` Overwrite, Payable Cancelled Sessions & Auto-Refund of Shipped Orders)
- **Category:** Backend (`Payments, Order Lifecycle & Data Integrity`)
- **Severity:** `CRITICAL`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.Services` (`CartService`, `OrderService`), `TechStore` (`CartController`), `TechStore.Api` (`CartsController`)
- **Exact File Path:** `TechStore.Services/Implementation/CartService.cs` & `TechStore.Services/Implementation/OrderService.cs`
- **Line Numbers:** `CartService.cs:258–295, 471–484, 500–528`; `OrderService.cs:66–171`
- **Description:** Five compounding defects corrupt order payment confirmation, shopping carts, inventory, and refunds:
  1. **Zero Stripe Webhook Integration:** Neither `TechStore` nor `TechStore.Api` exposes a Stripe webhook endpoint (`checkout.session.completed` / `checkout.session.expired`). If a customer closes their browser before redirect, paid orders remain `Pending` for up to 2 hours until `StockReservationCleanupService` runs — which commits stock **without** sending the payment confirmation email (`CartService.cs:473, 482`).
  2. **`PaymentDate` Overwritten Back to `0001-01-01` (`CartService.cs:261, 274–279, 293`):** `ConfirmOrderPayment` loads `orderHeader` as a tracked EF entity (`line 261`), runs `CommitStockReservationAsync` (`line 274`, which sets `PaymentDate = DateTimeOffset.UtcNow` via SQL `ExecuteUpdateAsync`, bypassing EF tracking), then mutates the stale tracked `orderHeader` in memory without setting `PaymentDate` (`lines 275–279`) and calls `_unitOfWork.Complete()` (`line 293`), overwriting `PaymentDate` in SQL back to its uninitialized default!
  3. **Destructive Full-Cart Wipe (`CartService.cs:523–525` & `290–293`):** Payment confirmation deletes **all** `ShoppingCart` rows for the user (`WHERE ApplicationUserId == ...`), silently wiping new items the user added in another tab or after abandoning an earlier checkout session.
  4. **Cancelled Unpaid Orders Remain Payable on Stripe (`OrderService.cs:81–157`):** When an Admin cancels an unpaid `Reserved` order via `OrderService.CancelOrder`, reserved stock is released back to `Products.StockQuantity`, **but `orderInDb.SessionId` is never expired on Stripe**. A customer completing payment on their open Stripe tab gets charged while `ConfirmOrderPayment` (`line 288`) sees `StockReservationStatus == "Released"` and returns early — taking money with zero order approval or stock!
  5. **Already-Shipped Orders Can Be Cancelled, Auto-Refunded & Auto-Restocked (`OrderService.cs:85, 121–144`):** `CancelOrder` does not block `OrderStatus == SD.Shipped`, issuing an immediate Stripe refund and adding shipped physical units back into `Products.StockQuantity`, and lacks a Stripe `IdempotencyKey` (`line 104`).
- **Steps to Reproduce:**
  1. Search the entire solution for `EventUtility.ConstructEvent` or `Stripe-Signature` — zero occurrences exist.
  2. Trace `CartService.ConfirmOrderPayment` (`lines 261–294`) alongside `CommitStockReservationAsync` (`lines 511–526`) to verify tracked `orderHeader` overwriting `PaymentDate` and full-user `ShoppingCarts.ExecuteDeleteAsync()`.
  3. Trace `OrderService.CancelOrder` (`lines 81–157`) and confirm no `SessionService.ExpireAsync` call or `OrderStatus == SD.Shipped` guard exists.
- **Expected Behavior:** Stripe webhooks must authoritatively reconcile payment events; `ConfirmOrderPayment` must be fully async without mixing tracked entities and `ExecuteUpdateAsync`; only line items belonging to the checkout should be cleared; cancelling an unpaid order must expire its Stripe session first; shipped orders must not be auto-cancelled/auto-restocked.
- **Actual Behavior:** Missing webhooks, corrupted `PaymentDate`, wiped carts, unfulfilled paid sessions after admin cancel, and automatic refund/restock of shipped goods.
- **Evidence:** `CartService.cs:261, 274-279, 293, 519, 523-525` and `OrderService.cs:85, 98-145`.
- **Business Impact:** Direct financial discrepancies, unfulfilled customer charges, inventory over-counting, lost customer receipts, and corrupted accounting timestamps.
- **Recommended Solution:** Add a signature-verified `POST /api/webhooks/stripe` endpoint; refactor `ConfirmOrderPayment` into `ConfirmOrderPaymentAsync` using pure atomic updates and targeted cart cleanup; expire open Stripe sessions inside `OrderService.CancelOrder`; enforce strict order state-machine transitions (`Pending -> Approved -> Processing -> Shipped`) and pass `IdempotencyKey` on refunds.
- **Estimated Complexity:** High (1–2 days)

---

## FE-001 — `/api/categories` Envelope Mismatch Crashes `/products` and `/seller` Pages with Uncaught `TypeError`

- **Issue ID:** `FE-001`
- **Title:** `/api/categories` Envelope Mismatch (`{ success, data }` vs `Category[]`) Crashes `/products` and `/seller` Pages with Uncaught `TypeError`
- **Category:** Frontend (`API Integration & Runtime Stability`)
- **Severity:** `CRITICAL`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.React` (`categoryService.ts`, `ProductsPage.tsx`, `SellerCenterPage.tsx`, `HomePage.tsx`) & `TechStore.Api` (`CategoriesController.cs`)
- **Exact File Path:** `TechStore.Api/Controllers/CategoriesController.cs` & `TechStore.React/src/services/categoryService.ts`
- **Line Numbers:** `CategoriesController.cs:15–31`; `categoryService.ts:4–10`; `ProductsPage.tsx:53, 64, 137`; `SellerCenterPage.tsx:18–21, 92`; `HomePage.tsx:27–30, 97`
- **Description:** `CategoriesController.Get()` returns `{ "success": true, "data": [...] }`, whereas `categoryService.getAll()` types and returns `r.data` directly as `Category[]`. As soon as `/api/categories` responds with `200 OK`, `categories` in React state becomes a plain object instead of an array, crashing `/products` and `/seller` with an uncaught `TypeError` white-screen and hiding categories on `/`.
- **Technical Explanation:**
  - Backend `CategoriesController.cs:19`: `return Ok(new { success = true, data = categories });`
  - Frontend `categoryService.ts:5`: `getAll: () => api.get<Category[]>('/categories').then((r) => r.data)`
  - On `ProductsPage.tsx:64`, `categories.find((c) => c.id === categoryId)` (and `line 137` `categories.map(...)`) throws `Uncaught TypeError: categories.find is not a function`.
  - On `SellerCenterPage.tsx:92`, `categories.map(...)` throws `Uncaught TypeError: categories.map is not a function`.
  - On `HomePage.tsx:97`, `categories.length > 0` evaluates `undefined > 0` (`false`), silently hiding the "Shop by Category" section.
  - Because `TechStore.React` has no React `ErrorBoundary`, the `TypeError` unmounts the entire application into a blank white screen.
- **Steps to Reproduce:**
  1. Compare `TechStore.Api/Controllers/CategoriesController.cs:19` (`Ok(new { success = true, data = categories })`) with `TechStore.React/src/services/categoryService.ts:5` (`api.get<Category[]>('/categories').then((r) => r.data)`).
  2. Compare with `ProductsPage.tsx:53, 64, 137` and `SellerCenterPage.tsx:20, 92`, where the resolved value is passed directly to `setCategories` and `.find()` / `.map()` are invoked during render.
- **Expected Behavior:** `CategoriesController` should return strongly typed `IEnumerable<CategoryDto>` directly (consistent with `ProductsController`, `OrdersController`, `WishlistController`), or `categoryService.ts` must unwrap `r.data.data`, backed by a top-level React `ErrorBoundary`.
- **Actual Behavior:** 100% crash rate on `/products` and `/seller` whenever `/api/categories` returns HTTP 200, plus missing categories on `/`.
- **Evidence:** `CategoriesController.cs:19` vs `categoryService.ts:5` & `ProductsPage.tsx:64, 137`.
- **Business Impact:** Complete failure of the primary React product catalog (`/products`) and Seller Center (`/seller`) workflows.
- **Recommended Solution:** Standardize `CategoriesController` to return `ActionResult<IEnumerable<CategoryDto>>` directly (or unwrap `(r.data as any).data ?? r.data` in `categoryService.ts` while updating `CategoriesControllerTests`), and wrap routes in a React `ErrorBoundary`.
- **Estimated Complexity:** Low (< 1 hour)

---

## FE-002 — Broken Product Image Architecture: Hardcoded `http://localhost:5292`, Split Upload Directories & Missing `UseStaticFiles()`

- **Issue ID:** `FE-002`
- **Title:** Broken Product Image Architecture: Hardcoded `http://localhost:5292`, Split Upload Directories & Missing `UseStaticFiles()` in `TechStore.Api`
- **Category:** Frontend & Backend Integration (`Media Serving & Configuration`)
- **Severity:** `CRITICAL`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.React` (6 components) & `TechStore.Api` (`Program.cs`)
- **Exact File Path:** `TechStore.Api/Program.cs` & `TechStore.React/src/components/ProductCard.tsx` (+ 5 other React files)
- **Line Numbers:** `TechStore.Api/Program.cs:34–37, 154–180`; `ProductCard.tsx:14, 37`; `CartDrawer.tsx:6, 84`; `Navbar.tsx:111`; `CheckoutPage.tsx:9, 169`; `ProductDetailsPage.tsx:11, 121`; `SellerCenterPage.tsx:101`
- **Description:** Every product image in `TechStore.React` hardcodes `http://localhost:5292` (the legacy MVC project's local HTTP port), while `TechStore.Api` writes seller-uploaded images to `TechStore.Api\Images\Products\` (`ContentRootPath`) and never calls `app.UseStaticFiles()`.
- **Technical Explanation:**
  1. `TechStore.Api/Program.cs:36` sets `options.WebRootPath = builder.Environment.ContentRootPath` (instead of `WebRootPath`) and omits `app.UseStaticFiles()`. Seller uploads via `POST /api/sellers/products` save to `TechStore.Api\Images\Products\*.webp`, which **neither** `TechStore.Api` nor `TechStore` MVC (`TechStore\wwwroot\Images\Products\`) serves — resulting in 100% `404 Not Found` for seller product images.
  2. Six React components hardcode `http://localhost:5292` directly into the production JS bundle (`assets/index-szfqcicv.js`), failing for all non-local users, breaking whenever the legacy MVC app is not running alongside the API, triggering HTTPS Mixed Content blocks in production, and producing malformed URLs (`http://localhost:5292https://...`) when external URLs are used.
- **Steps to Reproduce:**
  1. Inspect `TechStore.Api/Program.cs:34–37` and `154–180` (confirm `UseStaticFiles` is absent and `ContentRootPath` is used).
  2. Inspect `ProductCard.tsx:14, 37`, `CartDrawer.tsx:6, 84`, `Navbar.tsx:111`, `CheckoutPage.tsx:9, 169`, `ProductDetailsPage.tsx:11, 121`, and `SellerCenterPage.tsx:101`.
- **Expected Behavior:** Shared or object-storage media hosting served consistently by `TechStore.Api` (`app.UseStaticFiles()` with aligned `wwwroot` or cloud blob storage), proxied in `vite.config.ts` (`/Images`), and resolved in React via a shared `resolveImageUrl(path)` helper reading `import.meta.env.VITE_ASSET_BASE_URL`.
- **Actual Behavior:** Seller product images never load (404), standalone API+React deployments fail to load any product images, and production builds point all users' browsers to `http://localhost:5292`.
- **Evidence:** `TechStore.Api/Program.cs:36` (`options.WebRootPath = builder.Environment.ContentRootPath;`) & `ProductCard.tsx:14` (`const MVC_BASE = 'http://localhost:5292'`).
- **Business Impact:** Broken product imagery across catalog, search, cart, checkout, and seller center, rendering the e-commerce storefront visually non-functional outside a dual-server localhost setup.
- **Recommended Solution:** Configure shared media storage (or serve static `/Images` from `TechStore.Api` using a unified directory / Azure Blob / S3), add `/Images` proxy in `vite.config.ts`, and centralize URL resolution in a single `src/utils/media.ts` helper using `import.meta.env.VITE_API_ORIGIN`.
- **Estimated Complexity:** Medium (3–4 hours)

---

## DB-001 — Migration `20261006103334_AddProductSearchTextAndFullTextIndex` Crashes on Configured LocalDB (`IsFullTextInstalled = 0`), Leaving Schema Corrupted, Plus Converging Cascade Paths (`Msg 1785`)

- **Issue ID:** `DB-001`
- **Title:** Migration `20261006103334_AddProductSearchTextAndFullTextIndex` Crashes on Configured LocalDB (`IsFullTextInstalled = 0`), Leaving Schema Corrupted, Plus Converging Cascade Paths (`Msg 1785`)
- **Category:** Database (`EF Core Migrations & SQL Server Compatibility`)
- **Severity:** `CRITICAL`
- **Confidence Level:** Confirmed (100% — Empirically verified on host SQL engine)
- **Affected Component:** `TechStore.DataAccess` (`Migrations`, `ApplicationDbContext`, `DbInitializer`)
- **Exact File Path:** `TechStore.DataAccess/Migrations/20261006103334_AddProductSearchTextAndFullTextIndex.cs`, `20261006113311_AddVerifiedProductReviews.cs`, `TechStore.DataAccess/DbInitializer/DbInitializer.cs`
- **Line Numbers:** `20261006103334_AddProductSearchTextAndFullTextIndex.cs:13–42`; `20261006113311_AddVerifiedProductReviews.cs:34–52`; `DbInitializer.cs:34–46`
- **Description:**
  1. Both `appsettings.json` files target `Server=(localdb)\MSSQLLocalDB` (and `README.md:67` lists LocalDB/Express as supported). Empirical verification on `(localdb)\MSSQLLocalDB` (`Express Edition 15.0.4382.1`) confirmed **`SERVERPROPERTY('IsFullTextInstalled') = 0`**, and `dotnet ef migrations list` confirmed 9 pending migrations starting at `20261006102824` / `20261006103334`.
  2. Migration `20261006103334_AddProductSearchTextAndFullTextIndex` adds column `Products.SearchText` inside a transaction and then executes `CREATE FULLTEXT CATALOG` and `CREATE FULLTEXT INDEX` with `suppressTransaction: true` (`lines 30–41`). On LocalDB/Express without Full-Text Search, EF Core commits `AddColumn("SearchText")` first, then fails on `CREATE FULLTEXT CATALOG` (`SQL Error 7609`) without recording the migration in `__EFMigrationsHistory`.
  3. `DbInitializer.InitializeAsync()` (`lines 42–46`) catches the exception, logs only to `Console.WriteLine`, and returns — booting the app against an unmigrated database missing `IsApproved`, `StockQuantity`, `SellerProfiles`, `WishlistItems`, `ProductReviews`, and `Coupons`! Every subsequent restart fails with duplicate column `'SearchText'`.
  4. Additionally, `20261006113311_AddVerifiedProductReviews.cs:34–52` defines converging `Cascade` + `SetNull` foreign keys from `AspNetUsers` to `ProductReviews` (via direct `ApplicationUserId` `Cascade`, `Products` `Cascade`, and `OrderHeaders` `Cascade -> VerifiedOrderId SetNull`), triggering SQL Server `Msg 1785` on relational creation.
- **Steps to Reproduce:**
  1. Run read-only `dotnet ef migrations list --project TechStore.DataAccess --startup-project TechStore --no-build` (shows 9 pending migrations).
  2. Run read-only `sqlcmd -S "(localdb)\MSSQLLocalDB" -W -Q "SELECT CAST(SERVERPROPERTY('IsFullTextInstalled') AS INT)"` -> returns `0`.
  3. Inspect `20261006103334_AddProductSearchTextAndFullTextIndex.cs:30–41` and `DbInitializer.cs:42–46`.
- **Expected Behavior:** Full-text catalog/index DDL must check `IF SERVERPROPERTY('IsFullTextInstalled') = 1` before executing, `ProductService.SearchProductsAsync` must gracefully fall back to `LIKE` / `CONTAINS` checks when FTS is absent, `DbInitializer` must log via `ILogger` and fail fast on migration errors, and foreign key delete behaviors must avoid multiple cascade paths (`DeleteBehavior.Restrict`).
- **Actual Behavior:** Default LocalDB setup cannot complete migrations, corrupts the schema mid-migration, and fails every `FREETEXTTABLE` and catalog query.
- **Evidence:** See `PROJECT_AUDIT/evidence/logs/database-and-browser-audit-log.md` (`IsFullTextInstalled = 0`, 9 pending migrations).
- **Business Impact:** Complete startup/database deployment failure on the project's documented default database engine (`LocalDB` / `SQL Express`), blocking onboarding, local QA, and Express-hosted deployments.
- **Recommended Solution:** Wrap `CREATE FULLTEXT CATALOG` / `CREATE FULLTEXT INDEX` in `IF FULLTEXTSERVICEPROPERTY('IsFullTextInstalled') = 1 BEGIN ... END`, add a fallback parameterized `LIKE` query in `ProductService.SearchProductsAsync` when FTS is unavailable, change converging FKs (`OrderHeaders -> AspNetUsers`, `ProductReviews -> OrderHeaders`, `OrderDetails -> Products`) to `DeleteBehavior.Restrict`, and fail fast in `DbInitializer` on migration exceptions.
- **Estimated Complexity:** Medium (3–5 hours)

---

## QA-001 — Automated Test Suite Fails (`CartServiceTests.IncrementItem_WhenValid_IncreasesCountAndReturnsNewCount`)

- **Issue ID:** `QA-001`
- **Title:** Automated Test Suite Fails (`CartServiceTests.IncrementItem_WhenValid_IncreasesCountAndReturnsNewCount`)
- **Category:** QA & Automated Testing (`Broken Build / Regression Suite`)
- **Severity:** `CRITICAL`
- **Confidence Level:** Confirmed (100% — Executed via `dotnet test`)
- **Affected Component:** `TechStore.Tests` (`CartServiceTests`) & `TechStore.Services` (`CartService`)
- **Exact File Path:** `TechStore.Tests/Services/CartServiceTests.cs`
- **Line Numbers:** `137–156` (assertion failure at `line 154`), interacting with `TechStore.Services/Implementation/CartService.cs:300–308`
- **Description:** Executing `dotnet test TechStore.sln` fails with exit code `1` (34 passed, 1 failed). `IncrementItem_WhenValid_IncreasesCountAndReturnsNewCount` expects `4` but receives `0`.
- **Technical Explanation:** `CartService.IncrementItem` (`CartService.cs:304`) was updated to enforce `if (cart.Product == null || !cart.Product.IsApproved || cart.Count >= cart.Product.StockQuantity) return 0;`. However, `CartServiceTests.cs:140` still arranges `var cart = new ShoppingCart { Id = 10, ApplicationUserId = "user-1", Count = 3 };` with `cart.Product == null`. Consequently, `IncrementItem` short-circuits on `cart.Product == null` and returns `0` without calling `IncreaseCount` or `Complete()`.
- **Steps to Reproduce:**
  1. Run `dotnet test TechStore.sln --no-build --verbosity normal` in `d:\Projects\MVC\TechStore`.
  2. Observe failure at `CartServiceTests.cs:line 154`: `Expected result to be 4, but found 0 (difference of -4).`
- **Expected Behavior:** All committed unit tests must pass (`Exit Code 0`), and new business guards (`IsApproved`, `StockQuantity`) must update existing test fixtures and add dedicated negative boundary tests.
- **Actual Behavior:** The solution's test suite is currently red (`1 Failed`), proving changes were made to `CartService` without running `dotnet test` (and without CI enforcement).
- **Evidence:** `PROJECT_AUDIT/evidence/test-outputs/raw-build-test-audit-output.md` Section 2.
- **Business Impact:** Broken regression safety net; developers cannot trust or gate deployments on `dotnet test`.
- **Recommended Solution:** Populate `Product = new Product { Id = 1, IsApproved = true, StockQuantity = 10 }` in `CartServiceTests.cs:140`, add unit tests for unapproved products and `Count >= StockQuantity`, and enforce `dotnet test` in GitHub Actions CI.
- **Estimated Complexity:** Low (30 minutes)
