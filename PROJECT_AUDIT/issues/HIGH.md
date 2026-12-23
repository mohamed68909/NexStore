# High Severity Issues (`HIGH` — 22 Issues)

Every issue below is a **confirmed** major functional, security, architectural, performance, database, or accessibility problem with significant impact. Sensitive strings are redacted (`[REDACTED]`).

---

## SEC-007 — OTP Race Condition, Ignored `_userManager.UpdateAsync` `IdentityResult`, Unlimited Resend Counter Reset & Plaintext OTP Storage

- **Issue ID:** `SEC-007`
- **Title:** OTP Concurrency Race Condition, Ignored `_userManager.UpdateAsync` `IdentityResult`, Unlimited Resend Counter Reset & Plaintext OTP Storage
- **Category:** Security (`OWASP A07:2021 — Identification and Authentication Failures`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.Api` (`AuthController`), `TechStore` MVC (`VerifyOTP.cshtml.cs`, `VerifyLoginOTP.cshtml.cs`), `TechStore.Entities` (`ApplicationUser`)
- **Exact File Path:** `TechStore.Api/Controllers/AuthController.cs`, `TechStore/Areas/Identity/Pages/Account/VerifyOTP.cshtml.cs`, `TechStore.Entities/Models/ApplicationUser.cs`
- **Line Numbers:** `AuthController.cs:62–67, 102–107, 117–180, 214–225`; `VerifyOTP.cshtml.cs:76–92`; `ApplicationUser.cs:18–26`
- **Description:**
  1. Every call to `await _userManager.UpdateAsync(user)` in `AuthController` discards the returned `IdentityResult`. Under concurrent requests, EF Core optimistic concurrency (`ConcurrencyStamp`) causes `UpdateAsync` to return `Succeeded == false` without throwing, allowing parallel replay of a single OTP (`VerifyLoginOTP` `line 149` still issues a JWT!) and preventing `OTPFailedAttempts` increments (`line 130, 144`) from persisting.
  2. Both `AuthController.ResendVerification` (`line 171`) and `VerifyOTPModel.OnPostResendAsync` (`VerifyOTP.cshtml.cs:85`) reset `user.OTPFailedAttempts = 0` on every resend with no per-user cooldown or daily cap.
  3. `ApplicationUser.OTPCode` stores the raw 6-digit OTP in plaintext in `AspNetUsers` (`ApplicationUser.cs:19`) rather than a cryptographic hash.
- **Steps to Reproduce:** Inspect `AuthController.cs:126, 130, 144, 149` (unchecked `UpdateAsync` return value), `VerifyOTP.cshtml.cs:85`, and `ApplicationUser.cs:18–19`.
- **Expected Behavior:** Store HMAC-SHA256 hashed OTPs, consume/increment OTP attempts atomically via conditional SQL `ExecuteUpdateAsync` (or check `IdentityResult.Succeeded` and fail closed), and enforce per-account resend cooldowns.
- **Actual Behavior:** Ignored concurrency failures permit OTP replay and failed-attempt counter bypass; OTPs sit in plaintext in SQL.
- **Evidence:** `AuthController.cs:149`: `await _userManager.UpdateAsync(user);` (return value discarded before `CreateToken`).
- **Business Impact:** Weakened MFA brute-force resistance, single-use OTP replay, and live OTP exposure if database read access is compromised (including via `SEC-009`).
- **Recommended Solution:** Hash OTPs with HMAC-SHA256, check `IdentityResult.Succeeded` on every `UpdateAsync` call (returning `409`/`400` on concurrency conflict), and enforce a 60-second resend cooldown + daily cap.
- **Estimated Complexity:** Medium (3–4 hours)

---

## SEC-008 — Stored Cross-Site Scripting (XSS) via Unescaped DataTables Columns & Unsanitized `@Html.Raw`

- **Issue ID:** `SEC-008`
- **Title:** Stored XSS via Unescaped DataTables Columns (`order.js`, `products.js`) and Unsanitized `@Html.Raw` in Razor Views
- **Category:** Security (`OWASP A03:2021 — Injection / Cross-Site Scripting`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` MVC (`order.js`, `products.js`, Razor Views, `web.config`)
- **Exact File Path:** `TechStore/wwwroot/js/order.js`, `TechStore/wwwroot/js/products.js`, `TechStore/Areas/Customer/Views/Home/Details.cshtml`, `TechStore/Areas/Customer/Views/Cart/Index.cshtml`, `TechStore/Areas/Admin/Views/Category/Index.cshtml`, `TechStore/Views/Shared/_Toaster.cshtml`
- **Line Numbers:** `order.js:13–15`; `products.js:12–16`; `Home/Details.cshtml:166`; `Cart/Index.cshtml:151`; `Category/Index.cshtml:38`; `Category/Delete.cshtml:29`; `_Toaster.cshtml:6, 15, 24`; `web.config:11`
- **Description:** Customer-controlled checkout fields (`OrderHeader.Name`, `PhoneNumber`) and seller-controlled product fields (`Product.Name`, `Description`) are rendered into the DOM without HTML escaping by DataTables 1.13 (`order.js`, `products.js`) and via `@Html.Raw(...)` in Customer/Admin Razor views, while `web.config:11` permits `'unsafe-inline'` scripts.
- **Technical Explanation:** DataTables 1.13 injects string column values directly via `innerHTML` unless `render: $.fn.dataTable.render.text()` is configured. Consequently, untrusted customer input on `/Customer/Cart/Summary` or unapproved seller product data from `POST /api/sellers/products` executes inside an Administrator's authenticated browser session when viewing `/Admin/Order/Index` or `/Admin/Product/Index`. Once approved, `@Html.Raw(Model.Product.Description)` executes in every shopper's browser on `Home/Details` and `Cart/Index`. Additionally, `_Toaster.cshtml` interpolates `@TempData[...]` inside double-quoted JS string literals instead of `@Json.Serialize(...)`.
- **Steps to Reproduce:** Inspect `order.js:12–16`, `products.js:12–16`, `Home/Details.cshtml:166`, and `Cart/Index.cshtml:151` to confirm absence of `$.fn.dataTable.render.text()` and absence of server-side HTML sanitization prior to `@Html.Raw`.
- **Expected Behavior:** Escape all DataTables text columns using `render: $.fn.dataTable.render.text()`, sanitize any rich-text HTML server-side with `HtmlSanitizer` (or render plain Razor `@Model.Product.Description` for seller plain-text descriptions), and serialize `TempData` strings with `@Json.Serialize(...)`.
- **Actual Behavior:** Raw HTML/script markup stored in order or product fields renders unescaped in Admin and Customer browsers.
- **Evidence:** `Home/Details.cshtml:166` (`@Html.Raw(Model.Product.Description)`) and `order.js:13-14` (`{ "data": "name" }, { "data": "phoneNumber" }`).
- **Business Impact:** Customer-to-Admin privilege escalation (session hijacking / administrative CSRF actions from inside the Admin dashboard) and storefront-wide client-side compromise.
- **Recommended Solution:** Add `render: $.fn.dataTable.render.text()` to all DataTables text columns in `order.js` and `products.js`, replace `@Html.Raw` on product descriptions with standard Razor encoding (or sanitize on write via `Ganss.Xss.HtmlSanitizer`), and use `@Json.Serialize` in `_Toaster.cshtml`.
- **Estimated Complexity:** Low (2–3 hours)

---

## SEC-009 — Sensitive Credential & Auth Metadata Exposure in `/Admin/Order/GetData` JSON Endpoint

- **Issue ID:** `SEC-009`
- **Title:** `/Admin/Order/GetData` Serializes Full `ApplicationUser` Entities Including `PasswordHash`, `SecurityStamp` & Active `OTPCode`
- **Category:** Security (`OWASP A02:2021 — Cryptographic Failures / Excessive Data Exposure`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` Admin (`OrderController`) & `OrderService`
- **Exact File Path:** `TechStore/Areas/Admin/Controllers/OrderController.cs` & `TechStore.Services/Implementation/OrderService.cs`
- **Line Numbers:** `OrderController.cs:28–33`; `OrderService.cs:28–31`
- **Description:** `GET /Admin/Order/GetData` returns `Json(new { data = _orderService.GetAllOrders() })`, where `GetAllOrders()` eagerly includes `ApplicationUser` (`IdentityUser`) and serializes the entire entity graph to the browser.
- **Technical Explanation:** Because `ApplicationUser` inherits `IdentityUser` without `[JsonIgnore]` or DTO projection, `System.Text.Json` serializes `passwordHash`, `securityStamp`, `concurrencyStamp`, `otpCode`, `otpExpiry`, `otpPurpose`, `phoneNumberConfirmed`, and `twoFactorEnabled` for every customer who has ever placed an order — even though `wwwroot/js/order.js:15` only reads `applicationUser.email`. Combined with `SEC-008` (Stored XSS on the exact same page!), an attacker can exfiltrate every ordering customer's password hash and active OTP code in one request.
- **Steps to Reproduce:** Inspect `TechStore/Areas/Admin/Controllers/OrderController.cs:29–32` and `OrderService.cs:30` (`_unitOfWork.OrderHeader.GetAll(includeWord: "ApplicationUser")`).
- **Expected Behavior:** Project order rows into a minimal `AdminOrderListItemDto` (`Id`, `Name`, `PhoneNumber`, `CustomerEmail`, `OrderStatus`, `TotalPrice`, `OrderDate`).
- **Actual Behavior:** Full `IdentityUser` security columns (`PasswordHash`, `SecurityStamp`, `OTPCode`) are transmitted over HTTP JSON to the client.
- **Evidence:** `OrderController.cs:30-31`: `var orders = _orderService.GetAllOrders(); return Json(new { data = orders });`.
- **Business Impact:** Severe exposure of customer password hashes and live MFA OTPs to any compromised admin browser session, proxy log, or browser cache.
- **Recommended Solution:** Project `/Admin/Order/GetData` onto an explicit DTO containing only display fields, and never serialize `ApplicationUser` / `IdentityUser` entities directly in any controller.
- **Estimated Complexity:** Low (1 hour)

---

## SEC-010 — TOTP Authenticator 2FA Completely Bypassed During MVC Login & Unbound Pre-Auth OTP State

- **Issue ID:** `SEC-010`
- **Title:** TOTP Authenticator 2FA Completely Bypassed During MVC Login (`CheckPasswordSignInAsync` + Direct `SignInAsync` in `VerifyLoginOTP`)
- **Category:** Security (`OWASP A07:2021 — Identification and Authentication Failures`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` MVC Identity (`Login.cshtml.cs`, `VerifyLoginOTP.cshtml.cs`)
- **Exact File Path:** `TechStore/Areas/Identity/Pages/Account/Login.cshtml.cs` & `VerifyLoginOTP.cshtml.cs`
- **Line Numbers:** `Login.cshtml.cs:131–168`; `VerifyLoginOTP.cshtml.cs:31–84`
- **Description:** Although `/Identity/Account/Manage/TwoFactorAuthentication` lets users enroll a TOTP Authenticator app, `LoginModel` uses `CheckPasswordSignInAsync` (which never evaluates 2FA, rendering `if (result.RequiresTwoFactor)` on `line 165` dead unreachable code) and `VerifyLoginOTPModel` signs the user in directly via `_signInManager.SignInAsync(user, RememberMe)` (`line 79`).
- **Technical Explanation:** Furthermore, `VerifyLoginOTP` passes `email`, `returnUrl`, and `rememberMe` purely via URL query parameters and hidden form inputs (`VerifyLoginOTP.cshtml:14–16`) rather than an encrypted server-side two-factor pre-authentication cookie (`IdentityConstants.TwoFactorUserIdScheme`), decoupling Step 2 (OTP submission) from Step 1 (proof that the same browser session verified the user's password).
- **Steps to Reproduce:** Inspect `Login.cshtml.cs:131` (`CheckPasswordSignInAsync`), `line 165` (dead `result.RequiresTwoFactor` branch), and `VerifyLoginOTP.cshtml.cs:31–84`.
- **Expected Behavior:** Enforce enrolled TOTP 2FA when `user.TwoFactorEnabled == true`, and bind pre-authentication OTP state to an encrypted server-side session or `Identity.TwoFactorUserId` cookie rather than client-editable `email` form fields.
- **Actual Behavior:** TOTP Authenticator 2FA is completely ignored, and `VerifyLoginOTP` accepts arbitrary `Email` values in POST form data.
- **Evidence:** `Login.cshtml.cs:131, 165` and `VerifyLoginOTP.cshtml.cs:79`.
- **Business Impact:** Users who enable hardware/app-based TOTP MFA believe their accounts are protected by an authenticator app when in reality email access alone grants login, and Step 2 OTP verification is not session-bound to password proof.
- **Recommended Solution:** Store a short-lived signed pre-auth token (`IdentityConstants.TwoFactorUserIdScheme` or encrypted session key) upon password verification instead of passing `email` in hidden inputs, and route users with `TwoFactorEnabled` through `LoginWith2fa`.
- **Estimated Complexity:** Medium (3–4 hours)

---

## SEC-011 — Missing Rate Limiting on Registration/Reset Endpoints, Reverse-Proxy Global DoS & Shared GET/POST Quota Exhaustion

- **Issue ID:** `SEC-011`
- **Title:** Missing Rate Limiting on Registration/Reset Endpoints, Reverse-Proxy IP Bucketing Global DoS (`RemoteIpAddress`), and Shared GET/POST Quota Exhaustion
- **Category:** Security (`OWASP A04:2021 — Insecure Design` / `A05:2021 — Security Misconfiguration`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` (`Program.cs`, Identity Pages) & `TechStore.Api` (`Program.cs`, `AuthController`)
- **Exact File Path:** `TechStore/Program.cs`, `TechStore.Api/Program.cs`, `TechStore.Api/Controllers/AuthController.cs`, `TechStore/Areas/Identity/Pages/Account/Register.cshtml.cs`
- **Line Numbers:** `TechStore/Program.cs:82–95`; `TechStore.Api/Program.cs:129–145, 169–174`; `AuthController.cs:34`; `Register.cshtml.cs:28`; `ForgotPassword.cshtml.cs:21`
- **Description:**
  1. **Unprotected Auth Endpoints:** `POST /api/auth/register` (`AuthController.cs:34`), MVC `Register`, `ForgotPassword`, `ResetPassword`, and `ResendEmailConfirmation` lack `[EnableRateLimiting("AuthPolicy")]`, allowing unlimited automated user enumeration and outbound SMTP email bombing.
  2. **Global Auth DoS Behind Reverse Proxy:** Both `Program.cs` files partition `AuthPolicy` (5 permits/min) by `context.Connection.RemoteIpAddress?.ToString() ?? "unknown"` **without configuring `app.UseForwardedHeaders()`**. Behind IIS (`web.config`), Nginx, Cloudflare, or Azure App Service, `RemoteIpAddress` is the reverse proxy's single IP — meaning 5 login attempts in 1 minute from any visitor locks **every user worldwide** out with HTTP `429`.
  3. **MVC GET+POST Self-Lockout:** Applying the 5-req/min `AuthPolicy` across `GET` and `POST` on `Login`, `VerifyOTP`, and `VerifyLoginOTP` consumes **4 of 5 permits** during a single normal login (`GET Login` -> `POST Login` -> `GET VerifyLoginOTP` -> `POST VerifyLoginOTP`).
- **Steps to Reproduce:** Inspect `TechStore/Program.cs:84–95`, `TechStore.Api/Program.cs:129–145` (confirm `UseForwardedHeaders` is missing), and `AuthController.cs:34` (confirm `[EnableRateLimiting]` is absent on `Register`).
- **Expected Behavior:** Configure `ForwardedHeadersMiddleware` with trusted proxies, apply rate limiting to all auth/SMTP/checkout/search endpoints, exempt `GET` page renders from write-attempt quotas (or raise GET limits), and partition auth buckets by `(ClientIP, NormalizedEmail)`.
- **Actual Behavior:** Registration/reset endpoints are completely unthrottled while login throttles all users globally into a single bucket behind any reverse proxy.
- **Evidence:** `Program.cs:86` / `TechStore.Api/Program.cs:133` (`context.Connection.RemoteIpAddress?.ToString() ?? "unknown"`).
- **Business Impact:** SMTP reputation blacklisting via automated registration spam, and complete authentication outage (`429 Too Many Requests`) for all customers in production behind IIS/proxy.
- **Recommended Solution:** Configure `UseForwardedHeaders`, move `UseRateLimiter()` after `UseAuthentication()`, apply separate `AuthWritePolicy` (POST only) to `Register`, `Login`, `ForgotPassword`, `ResetPassword`, and OTP endpoints, and partition by client IP + target identifier.
- **Estimated Complexity:** Medium (2–3 hours)

---

## SEC-012 — Open Redirect / Phishing via Unvalidated `SuccessUrl` & `CancelUrl` and Wildcard `AllowedHosts: "*"` Host Header Poisoning

- **Issue ID:** `SEC-012`
- **Title:** Open Redirect / Phishing via Unvalidated `SuccessUrl` & `CancelUrl` in API Checkout and Wildcard `AllowedHosts: "*"` Host Header Poisoning
- **Category:** Security (`OWASP A01:2021 — Broken Access Control` / `A05:2021 — Security Misconfiguration`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.Api` (`CartsController`, `CartDto`), `TechStore` (`CartController`), `TechStore.React` (`CheckoutPage.tsx`)
- **Exact File Path:** `TechStore.Api/Controllers/CartsController.cs`, `TechStore.Api/DTOs/CartDto.cs`, `TechStore/Areas/Customer/Controllers/CartController.cs`, `TechStore.React/src/pages/Checkout/CheckoutPage.tsx`
- **Line Numbers:** `CartsController.cs:88–116`; `CartDto.cs:42–49`; `CartController.cs:65`; `CheckoutPage.tsx:60`; `appsettings.json:8`
- **Description:**
  1. `CheckoutDto.SuccessUrl` and `CancelUrl` (`CartDto.cs:42–49`) only validate `[Url]`, allowing any external domain to be embedded into a legitimate Stripe Checkout session's post-payment redirect.
  2. Both `CartsController.cs:102` and MVC `CartController.cs:65` build fallback Stripe callback URLs from `Request.Scheme + "://" + Request.Host` while both `appsettings.json` files set `"AllowedHosts": "*"` (allowing spoofed `Host` headers).
  3. `CheckoutPage.tsx:60` redirects via `window.location.href = result.paymentUrl` without validating `https://checkout.stripe.com`.
- **Steps to Reproduce:** Inspect `CartDto.cs:42–49`, `CartsController.cs:102–108`, `CartController.cs:65`, and `appsettings.json:8`.
- **Expected Behavior:** Construct Stripe `SuccessUrl` and `CancelUrl` server-side from a configured canonical `Frontend:BaseUrl` / `PublicBaseUrl` (or strictly validate origins against `Cors:AllowedOrigins`), restrict `AllowedHosts`, and verify `https://checkout.stripe.com` before client redirect.
- **Actual Behavior:** Arbitrary external URLs and spoofed `Host` headers are accepted for post-payment redirects.
- **Evidence:** `CartDto.cs:42-49` (`[Url] public string? SuccessUrl { get; set; }`) and `appsettings.json:8` (`"AllowedHosts": "*"`).
- **Business Impact:** Post-payment phishing attacks redirecting customers from legitimate `checkout.stripe.com` sessions to attacker-controlled lookalike sites leaking `orderId`.
- **Recommended Solution:** Derive callback URLs exclusively from trusted server configuration, configure explicit `AllowedHosts` in production, and validate `new URL(result.paymentUrl).hostname.endsWith('.stripe.com')` in `CheckoutPage.tsx`.
- **Estimated Complexity:** Low (1–2 hours)

---

## SEC-013 — Critical & High Known CVEs in NuGet and npm Dependency Trees

- **Issue ID:** `SEC-013`
- **Title:** Known Critical & High CVEs in NuGet and npm Dependency Trees (`System.Text.Encodings.Web`, `Mvc.ViewFeatures 2.1.2`, `MailKit 4.10.0`, `follow-redirects`, `picomatch`, `source-map-js`)
- **Category:** Security (`OWASP A06:2021 — Vulnerable and Outdated Components`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100% — Verified via `dotnet list package --vulnerable` & `npm audit`)
- **Affected Component:** `TechStore.Entities`, `TechStore.Utilities`, `TechStore`, `TechStore.React`
- **Exact File Path:** `TechStore.Entities/TechStore.Entities.csproj`, `TechStore.Utilities/TechStore.Utilities.csproj`, `TechStore/TechStore.csproj`, `TechStore.React/package-lock.json`
- **Line Numbers:** `TechStore.Entities.csproj:11`; `TechStore.Utilities.csproj:11`; `TechStore.csproj:15, 20`
- **Description:**
  - `TechStore.Entities.csproj:11` references EOL `Microsoft.AspNetCore.Mvc.ViewFeatures` `2.1.2` (from 2018), pulling in **Critical** `System.Text.Encodings.Web 4.5.0` (`GHSA-ghhp-997w-qr28`) and **High** `Microsoft.AspNetCore.Http 2.1.1`, `Newtonsoft.Json 11.0.2`, `System.Net.Http 4.3.0`, and `System.Text.RegularExpressions 4.3.0` across the solution.
  - `TechStore.Utilities.csproj:11` directly references vulnerable `MailKit 4.10.0` (`GHSA-9j88-vvj5-vhgr` Moderate + transitive `System.Security.Cryptography.Pkcs 8.0.1` High `GHSA-846f-f764-76mx`).
  - `TechStore.csproj:15, 20` references unused `Microsoft.EntityFrameworkCore.Sqlite 9.0.12` (pulling High `SQLitePCLRaw.lib.e_sqlite3 2.1.10` `GHSA-2m69-gcr7-jv3q`) and `Microsoft.VisualStudio.Web.CodeGeneration.Design 9.0.12` (pulling High `Microsoft.Build.Tasks.Core 17.7.2`).
  - `TechStore.React` has **6 High npm vulnerabilities** in `follow-redirects`, `picomatch`, and `source-map-js`.
- **Steps to Reproduce:** Run `dotnet list TechStore.sln package --vulnerable --include-transitive` and `npm audit --omit=dev` in `TechStore.React`.
- **Expected Behavior:** Zero known Critical/High CVEs in direct or transitive dependencies; pure `.NET 9` `FrameworkReference` or clean POCO entities without ASP.NET Core 2.1 packages.
- **Actual Behavior:** Multiple Critical, High, and Moderate advisories present across backend and frontend dependency graphs.
- **Evidence:** Full scan output saved in `PROJECT_AUDIT/evidence/test-outputs/raw-build-test-audit-output.md` Section 4.
- **Business Impact:** Exposure to known RCE/buffer-overflow/ReDoS/credential-leakage vulnerabilities in third-party libraries and compliance audit failures.
- **Recommended Solution:** Remove `Microsoft.AspNetCore.Mvc.ViewFeatures 2.1.2` from `TechStore.Entities` (replace with `<FrameworkReference Include="Microsoft.AspNetCore.App" />` in MVC/ViewModels or pure POCOs), upgrade `MailKit` to latest `4.x`, remove unused `EF.Sqlite` and mark `CodeGeneration.Design` `PrivateAssets="all"` (or remove), and run `npm audit fix` in `TechStore.React`.
- **Estimated Complexity:** Low (1–2 hours)

---

## SEC-014 — Raw Internal Exception Disclosure in Production (`GlobalExceptionHandler`) & SMTP STARTTLS Downgrade Risk (`EmailSender`)

- **Issue ID:** `SEC-014`
- **Title:** Raw Internal Exception Messages Exposed in Production (`GlobalExceptionHandler`) & SMTP `SecureSocketOptions.Auto` STARTTLS Stripping Risk
- **Category:** Security (`OWASP A05:2021 — Security Misconfiguration` / `A02:2021 — Cryptographic Failures`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.Api` (`GlobalExceptionHandler`) & `TechStore.Utilities` (`EmailSender`), `OTPService`
- **Exact File Path:** `TechStore.Api/Middleware/GlobalExceptionHandler.cs` & `TechStore.Utilities/EmailSender.cs`
- **Line Numbers:** `GlobalExceptionHandler.cs:29–40`; `EmailSender.cs:21–45`; `OTPService.cs:34–38`
- **Description:**
  1. `GlobalExceptionHandler` unconditionally sets `Detail = exception.Message` (`line 33`) on every HTTP `500` `ProblemDetails` response regardless of environment, leaking SQL table/constraint names, file system paths, and internal errors to unauthenticated callers.
  2. `EmailSender.SendEmailAsync` (`line 36`) connects using `SecureSocketOptions.Auto`, which falls back to cleartext SMTP if a network attacker strips `STARTTLS`, exposing SMTP credentials and login OTPs; it also lacks explicit timeouts (2-minute MailKit default) and `OTPService.SendOTPAsync` (`lines 34–38`) silently swallows all SMTP exceptions without logging.
- **Steps to Reproduce:** Inspect `GlobalExceptionHandler.cs:29–40`, `EmailSender.cs:35–44`, and `OTPService.cs:34–38`.
- **Expected Behavior:** Return a generic `"An unexpected internal error occurred."` message in non-Development environments (with a correlation `traceId`), enforce `SecureSocketOptions.StartTls` (or `SslOnConnect`), set a `10s` SMTP timeout, and log email failures via `ILogger<OTPService>`.
- **Actual Behavior:** Unredacted `exception.Message` is returned in production `500` responses, SMTP permits cleartext downgrade, and OTP delivery failures produce zero logs.
- **Evidence:** `GlobalExceptionHandler.cs:33` (`Detail = exception.Message`) and `EmailSender.cs:36` (`SecureSocketOptions.Auto`).
- **Business Impact:** Information disclosure aiding reconnaissance, potential cleartext interception of SMTP credentials/OTPs, and silent operational blindness when email delivery breaks.
- **Recommended Solution:** Inject `IHostEnvironment` into `GlobalExceptionHandler` to mask `Detail` outside Development, switch `EmailSender` to `SecureSocketOptions.StartTls` with `client.Timeout = 10_000`, and inject `ILogger<OTPService>` to log `SendEmailAsync` failures.
- **Estimated Complexity:** Low (1–2 hours)

---

## BE-002 — Synchronous Stripe HTTP Calls Inside Open SQL Server Transaction Hold Exclusive `Products` Row Locks & Leak Stripe Coupons

- **Issue ID:** `BE-002`
- **Title:** Synchronous Stripe HTTP Calls Inside Open SQL Transaction Hold Exclusive `Products` Row Locks & Leak Orphaned Stripe Coupons
- **Category:** Backend (`Concurrency, Reliability & Scalability`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.Services` (`CartService`)
- **Exact File Path:** `TechStore.Services/Implementation/CartService.cs`
- **Line Numbers:** `134–248`, `569–585`
- **Description:** `CreateStripeSessionAsync` opens an explicit SQL Server transaction (`line 134`), immediately executes `UPDATE Products SET StockQuantity = StockQuantity - ...` (`line 138`, acquiring exclusive `X` locks on `Products` rows), and **while holding those database write locks**, performs synchronous blocking HTTP calls over the internet to Stripe (`new Stripe.CouponService().Create(...)` at `line 194` and `sessionService.Create(options)` at `line 210`).
- **Technical Explanation:** Holding exclusive SQL locks across external network I/O (hundreds of ms up to Stripe's 80s timeout) serializes all checkouts and blocks concurrent catalog reads (under default SQL Server `READ COMMITTED`) for any overlapping product. Calling synchronous `.Create()` instead of `await .CreateAsync()` inside an `async` method also starves ASP.NET Core thread-pool threads. Additionally, if `sessionService.Create` or `CompleteAsync` fails after `Stripe.CouponService().Create` succeeds, the `catch` block (`lines 230–247`) never deletes the orphaned Stripe coupon.
- **Steps to Reproduce:** Trace `CartService.cs:134` (`BeginTransactionAsync`) -> `138` (`ReserveStockAsync`) -> `194` (`CouponService().Create`) -> `210` (`sessionService.Create`) -> `225` (`transaction.CommitAsync()`).
- **Expected Behavior:** Reserve stock and create the `Pending` order in a fast (< 10ms) local DB transaction and commit immediately; then call `await CouponService.CreateAsync` and `await SessionService.CreateAsync` *outside* the SQL transaction; finally save `SessionId` (compensating via `ReleaseReservationAsync` + `CouponService.DeleteAsync` if Stripe fails).
- **Actual Behavior:** Synchronous external Stripe API calls execute inside an active SQL transaction holding exclusive `Products` locks.
- **Evidence:** `CartService.cs:134, 138, 194, 210, 225`.
- **Business Impact:** Severe checkout lock contention, SQL deadlock/timeout spikes, and thread-pool exhaustion under moderate concurrent checkout traffic or Stripe API slowdowns.
- **Recommended Solution:** Split checkout into a two-step saga (short local DB transaction to reserve stock -> async Stripe API calls -> short DB update for `SessionId`, with compensating release + coupon cleanup in `catch`).
- **Estimated Complexity:** Medium (3–4 hours)

---

## BE-003 — Unlimited Coupon Multi-Redemption Abuse & Complete Absence of Coupon Support in REST API / React SPA

- **Issue ID:** `BE-003`
- **Title:** Unlimited Coupon Multi-Redemption Abuse (Zero Usage Tracking) & Complete Absence of Coupon Support in `TechStore.Api` and `TechStore.React`
- **Category:** Backend & API Parity (`Promotions & Financial Controls`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.Entities` (`Coupon`), `TechStore.Services` (`CartService`), `TechStore.Api` (`CartsController`, `CartDto`), `TechStore.React` (`CheckoutPage.tsx`)
- **Exact File Path:** `TechStore.Entities/Models/Coupon.cs`, `TechStore.Services/Implementation/CartService.cs`, `TechStore.Api/Controllers/CartsController.cs`, `TechStore.Api/DTOs/CartDto.cs`
- **Line Numbers:** `Coupon.cs:5–24`; `CartService.cs:72–115, 180, 192–204`; `CartsController.cs:88–121`; `CartDto.cs:17–50`
- **Description:**
  1. `Coupon` has no `MaxUses`, `UsedCount`, or `MaxUsesPerUser` fields (and no `CouponRedemptions` table). Any active fixed-amount or percentage coupon can be redeemed an **unlimited** number of times by the same user by splitting items across separate orders (and when `DiscountValue >= Subtotal`, `TotalPrice` becomes `0m`).
  2. `TechStore.Api` exposes zero coupon validation endpoints, `CheckoutDto` omits `CouponCode`, `CartDto`/`OrderHeaderDto` omit `DiscountAmount` and `CouponCode`, and `TechStore.React` has no coupon UI at all.
- **Steps to Reproduce:** Inspect `Coupon.cs:5–24`, `CartService.cs:72–100`, `CartDto.cs:17–50`, and `TechStore.React/src/pages/Checkout/CheckoutPage.tsx`.
- **Expected Behavior:** Coupons enforce global and per-user redemption limits atomically at checkout, validate Stripe's minimum charge threshold (`>= $0.50` or explicit `$0` order handling), and work consistently across both MVC and API/React checkouts.
- **Actual Behavior:** Unlimited coupon reuse in MVC and 0% coupon support in `TechStore.Api` / `TechStore.React`.
- **Evidence:** `Coupon.cs` model definition (no usage count properties) and `CartDto.cs:37–50` (`CheckoutDto` lacks `CouponCode`).
- **Business Impact:** Promotional budget abuse via unlimited repeat redemptions and broken feature parity for all React storefront customers.
- **Recommended Solution:** Add `MaxRedemptions`, `TimesRedeemed`, and `PerUserLimit` (with a `CouponRedemptions` table updated atomically during checkout), add `POST /api/carts/validate-coupon` + `CheckoutDto.CouponCode`, and add coupon input/summary display to `CheckoutPage.tsx`.
- **Estimated Complexity:** Medium (4–6 hours)

---

## BE-004 — Typo `asp-action="StartProccess"` in Admin Order Details View Returns HTTP 404, Blocking Order Fulfillment

- **Issue ID:** `BE-004`
- **Title:** Typo `asp-action="StartProccess"` in Admin Order Details View Returns HTTP 404, Blocking Entire Admin Order Processing & Shipping Workflow
- **Category:** Backend / MVC Views (`Core Business Workflow Failure`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` Admin (`Order/Details.cshtml` & `OrderController.cs`)
- **Exact File Path:** `TechStore/Areas/Admin/Views/Order/Details.cshtml` & `TechStore/Areas/Admin/Controllers/OrderController.cs`
- **Line Numbers:** `Details.cshtml:149`; `OrderController.cs:53`
- **Description:** During a prior cleanup (`FIX 11`), `OrderController.StartProccess` was renamed to `StartProcess` (`OrderController.cs:53`), **but `Areas/Admin/Views/Order/Details.cshtml:149` was left as `asp-action="StartProccess"`**. Because the **"Ship Order Now"** button (`line 153`) only renders when `Model.OrderHeader.OrderStatus == SD.Processing`, clicking **"Start Processing"** fails with HTTP `404 Not Found` and **no order can ever transition from `Approved` to `Processing` or `Shipped` via the Admin UI** (and no API admin endpoint exists either).
- **Steps to Reproduce:**
  1. Compare `TechStore/Areas/Admin/Views/Order/Details.cshtml:149` (`asp-action="StartProccess"`) against `TechStore/Areas/Admin/Controllers/OrderController.cs:53` (`public async Task<IActionResult> StartProcess()`).
- **Expected Behavior:** Clicking **"Start Processing"** invokes `OrderController.StartProcess()`, transitions the order to `Processing`, sends the customer notification email, and reveals the **"Ship Order Now"** action.
- **Actual Behavior:** Form submission posts to `/Admin/Order/StartProccess` -> HTTP `404 Not Found`, deadlocking order fulfillment.
- **Evidence:** `Details.cshtml:149`: `<button type="submit" asp-action="StartProccess" ...>` vs `OrderController.cs:53`: `public async Task<IActionResult> StartProcess()`.
- **Business Impact:** Complete operational breakdown of Admin order processing and shipping across the platform.
- **Recommended Solution:** Change `asp-action="StartProccess"` to `asp-action="StartProcess"` in `TechStore/Areas/Admin/Views/Order/Details.cshtml:149` and add an integration test covering Admin order lifecycle transitions.
- **Estimated Complexity:** Low (5 minutes)

---

## BE-005 — Split-Brain Data Access (`IUnitOfWork` + Optional `ApplicationDbContext? = null`), Premature `UnitOfWork.Dispose()` & Sync-over-Async Blocking

- **Issue ID:** `BE-005`
- **Title:** Split-Brain Data Access (`IUnitOfWork` + Optional `ApplicationDbContext? = null` Null-Traps), Premature `UnitOfWork.Dispose()`, and Sync-over-Async Blocking
- **Category:** Backend (`Architecture, Dependency Injection & Async Correctness`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.Services` & `TechStore.DataAccess` (`UnitOfWork`)
- **Exact File Path:** `TechStore.DataAccess/Implementation/UnitOfWork.cs`, `TechStore.Services/Implementation/CartService.cs`, `ProductService.cs`, `OrderService.cs`, `DashboardService.cs`
- **Line Numbers:** `UnitOfWork.cs:47–50`; `CartService.cs:22, 254–255, 274, 380–381`; `ProductService.cs:21, 92, 123, 155`; `OrderService.cs:21`; `DashboardService.cs:21, 59`
- **Description:**
  1. **Split-Brain Persistence & Null Landmines:** `CartService`, `ProductService`, `OrderService`, and `DashboardService` inject **both** `IUnitOfWork` and an optional `ApplicationDbContext? context = null` (left optional only so legacy unit tests compile without passing a `DbContext`), then dereference `_context!` with null-forgiving operators (`ProductService.cs:92, 123, 155`; `CartService.cs:380`), throwing `NullReferenceException` whenever constructed without `context`.
  2. **DI Lifetime Conflict (`UnitOfWork.Dispose`):** `UnitOfWork` implements `IDisposable` and manually calls `_context.Dispose()` (`UnitOfWork.cs:49`) on a `Scoped` `ApplicationDbContext` shared with `UserManager`, `OrderNotificationService`, and services in the same HTTP request.
  3. **Sync-over-Async Blocking:** `CartService.CreateStripeSession` (`line 255`), `ConfirmOrderPayment` (`line 274`), and `CreateOrderWithoutPayment` (`line 381`) call `.GetAwaiter().GetResult()` on async DB/HTTP methods, risking thread-pool starvation under load.
- **Steps to Reproduce:** Inspect constructor signatures and `.GetAwaiter().GetResult()` calls in `CartService.cs` and `ProductService.cs`, and `UnitOfWork.cs:47–50`.
- **Expected Behavior:** Single unified async data-access abstraction without optional `= null` service constructor parameters, DI container sole ownership of `ApplicationDbContext` disposal, and end-to-end `async`/`await` from controllers through repositories.
- **Actual Behavior:** Dual persistence abstractions, `_context!` null traps, manual shared-`DbContext` disposal, and synchronous thread blocking.
- **Evidence:** `UnitOfWork.cs:49` (`_context.Dispose();`), `CartService.cs:274` (`.GetAwaiter().GetResult()`), `ProductService.cs:92` (`_context!.Products`).
- **Business Impact:** Fragile architecture prone to runtime `NullReferenceException` / `ObjectDisposedException` errors and reduced server throughput under concurrent requests.
- **Recommended Solution:** Remove `IDisposable` from `IUnitOfWork`/`UnitOfWork` (letting DI dispose `ApplicationDbContext`), make `ApplicationDbContext` a required dependency (or consolidate onto `ApplicationDbContext` directly), and convert remaining synchronous controller/service actions to `async Task`.
- **Estimated Complexity:** Medium (1 day)

---

## BE-006 — Verified Product Review Bypasses & Concurrent Duplicate `ShoppingCart` Rows

- **Issue ID:** `BE-006`
- **Title:** Verified Product Review Bypasses (Pre-Delivery Submission, Post-Refund Retention, Seller Self-Review, Missing API Moderation) & Duplicate `ShoppingCart` Rows Race
- **Category:** Backend (`Marketplace Integrity & Data Consistency`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.Services` (`ProductReviewService`, `CartService`) & `TechStore.Api` (`ProductReviewsController`)
- **Exact File Path:** `TechStore.Services/Implementation/ProductReviewService.cs`, `TechStore.Api/Controllers/ProductReviewsController.cs`, `TechStore.Services/Implementation/CartService.cs`
- **Line Numbers:** `ProductReviewService.cs:41–108`; `ProductReviewsController.cs:69–88`; `CartService.cs:338–366`
- **Description:**
  1. `ProductReviewService.GetVerifiedOrderIdAsync` (`lines 99–107`) treats any order with `PaymentStatus == SD.Approve && OrderStatus != SD.Cancelled` as eligible — allowing buyers to submit a "Verified Purchase" review immediately after paying (*before shipping*), get it approved, and then cancel/refund the order while keeping their published review live forever.
  2. Sellers are not prevented from purchasing and reviewing their own `SellerProfileId` listings; concurrent `SubmitAsync` calls throw an unhandled `500 DbUpdateException` (`line 74`); and `TechStore.Api` has **zero** admin review moderation endpoints.
  3. `ShoppingCarts` lacks a unique `(ApplicationUserId, ProductId)` index (`ApplicationDbContext.cs:41–47`), so concurrent `AddToCart` calls insert duplicate rows for the same product and bypass `StockQuantity` validation (`CartService.cs:345–358`).
- **Steps to Reproduce:** Inspect `ProductReviewService.cs:99–107`, `ProductReviewsController.cs`, and `CartService.cs:345–358` + `ApplicationDbContext.cs:41–47`.
- **Expected Behavior:** Restrict review submission to `OrderStatus == SD.Shipped` (and revoke/flag reviews if later refunded), block seller self-reviews, catch `DbUpdateException` returning `409 Conflict`, and enforce a unique `(ApplicationUserId, ProductId)` index on `ShoppingCarts`.
- **Actual Behavior:** Fake "verified" reviews survive refunds, sellers can self-review, and concurrent cart additions create duplicate rows exceeding stock.
- **Evidence:** `ProductReviewService.cs:103-104` (`detail.OrderHeader.PaymentStatus == SD.Approve && detail.OrderHeader.OrderStatus != SD.Cancelled`).
- **Business Impact:** Manipulation of marketplace trust ratings and inconsistent shopping cart / stock state.
- **Recommended Solution:** Require `OrderStatus == SD.Shipped` for review eligibility, hide reviews tied to refunded orders, forbid `product.SellerProfile?.ApplicationUserId == userId`, expose Admin review moderation in `TechStore.Api`, and add a unique composite index on `ShoppingCarts(ApplicationUserId, ProductId)`.
- **Estimated Complexity:** Medium (4 hours)

---

## FE-003 — Non-String `ProblemDetails` Error Objects Crash `CartContext` (`react-hot-toast`) & Checkout Swallows Plain-String Errors

- **Issue ID:** `FE-003`
- **Title:** Passing Non-String `ProblemDetails` Objects to `toast.error()` in `CartContext` Crashes React Tree & Checkout Swallows Plain-String Backend Errors
- **Category:** Frontend (`Error Handling & Runtime Stability`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.React` (`CartContext.tsx`, `CheckoutPage.tsx`, `LoginPage.tsx`, `RegisterPage.tsx`, `AccountPage.tsx`)
- **Exact File Path:** `TechStore.React/src/context/CartContext.tsx` & `TechStore.React/src/pages/Checkout/CheckoutPage.tsx`
- **Line Numbers:** `CartContext.tsx:59–61`; `CheckoutPage.tsx:62`; `LoginPage.tsx:26, 42`; `RegisterPage.tsx:48–53`
- **Description:**
  1. `CartContext.tsx:60` calls `toast.error(error.response?.data ?? 'Failed to add to cart')`. Whenever `TechStore.Api` returns a `400` `ValidationProblemDetails` object or a `500` `ProblemDetails` object (`GlobalExceptionHandler.cs:29–40`), `error.response.data` is a plain JS object — causing `react-hot-toast` to render an object as a React child and **crash the entire React application** (`Objects are not valid as a React child`).
  2. Conversely, `CheckoutPage.tsx:62` reads `err?.response?.data?.message || 'Checkout failed...'`, while `CartsController.Checkout` (`CartsController.cs:95, 119`) returns **plain strings** (`"Not enough stock is available..."`), so real stock/coupon/gateway failure messages are always discarded!
  3. On HTTP `429` (`AuthPolicy` empty body), `LoginPage.tsx:26` misleadingly displays `"Login failed. Please check your credentials."` instead of a rate-limit notice.
- **Steps to Reproduce:** Inspect `CartContext.tsx:60` vs `GlobalExceptionHandler.cs:29–40` (`ProblemDetails` object), and `CheckoutPage.tsx:62` vs `CartsController.cs:95, 119` (plain `string` body).
- **Expected Behavior:** A centralized `extractErrorMessage(error: unknown, fallback: string): string` utility safely handles `string`, `ProblemDetails.detail`, `ValidationProblemDetails.errors`, `{ message }`, HTTP `429`, and network errors, always returning a guaranteed `string`.
- **Actual Behavior:** `500`/`400` JSON objects crash React in `CartContext`, while plain-string `400` messages are swallowed on Checkout and `429`s masquerade as wrong passwords.
- **Evidence:** `CartContext.tsx:60`: `toast.error(error.response?.data ?? 'Failed to add to cart')`.
- **Business Impact:** White-screen application crashes during transient API failures and confusing user error feedback during checkout and login.
- **Recommended Solution:** Create `src/utils/error.ts` (`getErrorMessage`) normalizing all ASP.NET Core error shapes + HTTP `429` status codes, and use it across every `toast.error` call.
- **Estimated Complexity:** Low (1–2 hours)

---

## FE-004 — Unverified Account Login Dead-End in React SPA (Permanent Verification Lockout)

- **Issue ID:** `FE-004`
- **Title:** Unverified Account Login Dead-End in React SPA (Permanent Account Lockout If User Leaves `/register` Before Completing OTP)
- **Category:** Frontend & API Auth (`Authentication User Flow`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.React` (`LoginPage.tsx`, `RegisterPage.tsx`) & `TechStore.Api` (`AuthController.cs`)
- **Exact File Path:** `TechStore.React/src/pages/Login/LoginPage.tsx`, `TechStore.React/src/pages/Register/RegisterPage.tsx`, `TechStore.Api/Controllers/AuthController.cs`
- **Line Numbers:** `LoginPage.tsx:17–31`; `RegisterPage.tsx:25, 59–115`; `AuthController.cs:37, 92–95`
- **Description:** The email-verification OTP screen (`POST /api/auth/verify-otp` & `POST /api/auth/resend-verification`) exists **only** inside transient in-memory state (`step === 'otp'`) on `RegisterPage.tsx:25`. If a newly registered user refreshes the tab, closes their browser, or clicks away before entering the 6-digit code:
  1. Logging in on `/login` fails with HTTP `401 "Please verify your account using OTP."` (`AuthController.cs:94`) with **no button or screen to enter or resend the verification code**.
  2. Registering again on `/register` fails with HTTP `400 "Email is taken"` (`AuthController.cs:37`).
- **Steps to Reproduce:** Trace `RegisterPage.tsx:25` (`useState<'form' | 'otp'>('form')`) -> reload page -> attempt login (`LoginPage.tsx:17–31` & `AuthController.cs:92–95`) -> attempt re-registration (`AuthController.cs:37`).
- **Expected Behavior:** Attempting to log in with an unconfirmed account (with valid password) should return a structured `{ requiresEmailVerification: true, email }` challenge (or `/verify-email?email=...` route) allowing the user to resend and enter their email confirmation OTP.
- **Actual Behavior:** Any user interrupted during registration OTP entry is permanently locked out of their email address in the React SPA.
- **Evidence:** `AuthController.cs:92-95` returns plain string `Unauthorized("Please verify your account using OTP.")`, and `LoginPage.tsx:20-23` only transitions to OTP UI when `'requiresTwoFactor' in result`.
- **Business Impact:** Permanent loss of new customer sign-ups whenever browser reloads, mobile app switches, or delayed emails occur during registration.
- **Recommended Solution:** Add a dedicated `/verify-email` route (or handle `requiresEmailVerification` in `LoginPage.tsx` + `AuthController.Login` after verifying the password) wired to `authService.resendVerification` and `authService.verifyOtp`.
- **Estimated Complexity:** Low (2 hours)

---

## FE-005 — Dual `localStorage` JWT Exposure, `refreshUser()` Token Desync & Indiscriminate `401` Session Wipe

- **Issue ID:** `FE-005`
- **Title:** Dual `localStorage` JWT Exposure, Token Desync in `refreshUser()`, and Indiscriminate Global `401` Interceptor Wiping Active Sessions
- **Category:** Frontend (`SPA Session & Security Management`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.React` (`AuthContext.tsx`, `api.ts`) & `TechStore.Api` (`OrdersController.cs`)
- **Exact File Path:** `TechStore.React/src/context/AuthContext.tsx`, `TechStore.React/src/services/api.ts`, `TechStore.Api/Controllers/OrdersController.cs`
- **Line Numbers:** `AuthContext.tsx:23–56`; `api.ts:10, 18–29`; `OrdersController.cs:51–53`
- **Description:**
  1. `AuthContext.login` stores the 7-day JWT twice in `localStorage` (`techstore_token` AND inside `techstore_user` JSON), exposing long-lived bearer tokens to any XSS script.
  2. `AuthContext.refreshUser()` (`lines 45–56`) updates `localStorage.setItem('techstore_user', ...)` with the response from `/api/auth/me` **but forgets to update `localStorage.setItem('techstore_token', freshUser.token)`**, leaving `api.ts` sending the stale token.
  3. `api.ts:21–26` wipes `localStorage` and dispatches `'auth:logout'` on **every** HTTP `401` response — including failed login attempts AND `OrdersController.GetOrderDetails` (`OrdersController.cs:53`), which wrongly returns `401 Unauthorized` instead of `403 Forbid` when a logged-in user visits another user's order URL, **logging the user completely out of the app**!
  4. `AuthContext` (`lines 23–30`) trusts unvalidated `JSON.parse(localStorage.getItem('techstore_user'))` on startup without checking token expiry or `user.name` presence (`user.name.charAt(0)` in `Navbar.tsx:159` crashes if `name` is missing).
- **Steps to Reproduce:** Inspect `AuthContext.tsx:25–50`, `api.ts:21–26`, and `OrdersController.cs:51–53`.
- **Expected Behavior:** Store short-lived access tokens in memory (backed by `HttpOnly; Secure; SameSite=Strict` refresh cookies), keep token state in a single source of truth, return `403`/`404` on resource authorization failures, and ignore `/auth/login` in session-expiry interceptors.
- **Actual Behavior:** Duplicate `localStorage` tokens desync on `refreshUser()`, and resource ownership checks wipe active user sessions.
- **Evidence:** `AuthContext.tsx:48-50` (updates `techstore_user` only) & `api.ts:21-25` + `OrdersController.cs:53` (`return Unauthorized(...)`).
- **Business Impact:** Unexpected forced logouts, stale token bugs after seller role upgrades, and amplified XSS token theft impact.
- **Recommended Solution:** Update `OrdersController.cs:53` to return `NotFound()` / `Forbid()`, exclude `/auth/*` endpoints from the `401` logout interceptor, remove `token` duplication inside `techstore_user`, and migrate toward `HttpOnly` refresh cookies + in-memory access tokens.
- **Estimated Complexity:** Medium (3–4 hours)

---

## FE-006 — Post-Stripe Redirect Cart Race Condition, `<StrictMode>` Double-Cancel `409` Toast, False `"Added to Cart!"` & `[Phone]` `""` `400` Failure

- **Issue ID:** `FE-006`
- **Title:** Post-Stripe Redirect Cart Race Condition, `<StrictMode>` Double-Cancel `409` Error Toast, False `"Added to Cart!"` State & `[Phone]` Empty-String `400` Blocking Profile Saves
- **Category:** Frontend (`Checkout, Cart & Account Functional Defects`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.React` (`OrdersPage.tsx`, `CheckoutPage.tsx`, `ProductDetailsPage.tsx`, `AccountPage.tsx`) & `TechStore.Api` (`AccountDto.cs`)
- **Exact File Path:** `TechStore.React/src/pages/Orders/OrdersPage.tsx`, `CheckoutPage.tsx`, `ProductDetailsPage.tsx`, `AccountPage.tsx`, `TechStore.Api/DTOs/AccountDto.cs`
- **Line Numbers:** `OrdersPage.tsx:23–41`; `CheckoutPage.tsx:25–38`; `ProductDetailsPage.tsx:65–70`; `AccountPage.tsx:13, 25, 36`; `AccountDto.cs:27–29`
- **Description:**
  1. **Stale Cart After Payment (`OrdersPage.tsx:23–41`):** On `/orders?payment=success&id=X`, `CartProvider` fetches `/api/carts` concurrently before `POST /api/carts/confirm/X` finishes clearing the DB cart, and `OrdersPage` never calls `fetchCart()` afterward — leaving already-purchased items in the Navbar badge and `CartDrawer`! Calling `setSearchParams` inside the effect (`line 30`) with `[searchParams]` in deps (`line 41`) also double-fetches `/api/orders`.
  2. **`<StrictMode>` Double-Cancel Error Toast (`CheckoutPage.tsx:25–36`):** On `/checkout?payment=cancelled&orderId=X`, React 19 `<StrictMode>` (`main.tsx:7`) runs the effect twice concurrently; the second `POST /api/carts/cancel/X` hits `409 Conflict` and displays a red error toast alongside the green cancellation toast!
  3. **False `"✓ Added to Cart!"` (`ProductDetailsPage.tsx:65–70`):** `addToCart` catches errors internally without rethrowing or returning `boolean`, so `setAdded(true)` runs unconditionally even when logged out or out of stock.
  4. **Profile Save Blocked by Empty Phone (`AccountPage.tsx:13, 25, 36` vs `AccountDto.cs:27–29`):** `AccountPage` sends `"phoneNumber": ""` when the optional phone input is blank, which `.NET`'s `[Phone]` attribute rejects (`""` is invalid; only `null` or a valid phone passes), returning `400 Bad Request`!
- **Steps to Reproduce:** Inspect each cited line in `OrdersPage.tsx`, `CheckoutPage.tsx`, `ProductDetailsPage.tsx`, and `AccountPage.tsx` + `AccountDto.cs:27`.
- **Expected Behavior:** Refresh `CartContext` after `confirmCheckout` resolves; guard one-shot redirect effects with a `useRef` deduplication flag; return `Promise<boolean>` from `addToCart`; normalize blank optional strings to `null` (`phoneNumber.trim() || null`).
- **Actual Behavior:** Stale post-payment carts, spurious `409` error toasts on cancel, green success button on failed cart add, and broken profile edits for users without phone numbers.
- **Evidence:** `ProductDetailsPage.tsx:67-68` (`await addToCart(...); setAdded(true);`), `AccountDto.cs:27` (`[Phone] public string? PhoneNumber`), `OrdersPage.tsx:27-30`.
- **Business Impact:** Broken user trust across the core e-commerce conversion funnel (Add to Cart -> Checkout -> Order Confirmation -> Profile Management).
- **Recommended Solution:** Return `boolean` from `CartContext.addToCart`, await `fetchCart()` after `confirmCheckout`, deduplicate URL-param effects via `useRef`, and send `phoneNumber: profile.phoneNumber.trim() || undefined` in `AccountPage.tsx`.
- **Estimated Complexity:** Low (2–3 hours)

---

## UX-001 — MVC Admin `_Dashboard.cshtml` Mixes Bootstrap 4.6 CSS with Bootstrap 5.3 Markup/JS & Loads Duplicate jQuery/Toastr

- **Issue ID:** `UX-001`
- **Title:** Admin `_Dashboard.cshtml` Mixes Bootstrap 4.6 CSS (`adminlte.min.css`) with Bootstrap 5.3 Markup/JS and Loads Duplicate jQuery & Toastr
- **Category:** UI/UX & Frontend Architecture (`Design System & Script Conflict`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` Admin Layout & All 16 Admin Views
- **Exact File Path:** `TechStore/Views/Shared/_Dashboard.cshtml` & `TechStore/Views/Shared/_Toaster.cshtml`
- **Line Numbers:** `_Dashboard.cshtml:12–16, 192, 299, 315`; `_Toaster.cshtml:3–22`
- **Description:**
  1. `_Dashboard.cshtml:12` loads AdminLTE 3.2.0 (`adminlte.min.css`), which embeds **Bootstrap 4.6.1 CSS**, and omits both Bootstrap 5 CSS and `~/css/site.css`. Yet `_Dashboard.cshtml:16` loads **Bootstrap 5.3.2 JS** and all 16 Admin views use Bootstrap 5 CSS classes (`form-select`, `form-label`, `fw-bold`, `me-*`, `ms-*`, `gap-*`, `g-*`, `text-end`) plus `site.css` classes (`bg-soft-danger`, `image-preview-wrapper`). Consequently, `<select class="form-select">` controls render unstyled, BS5 spacing/grid utilities fail, and AdminLTE BS4 `data-toggle="dropdown"` (`line 192`) fails under BS5 JS.
  2. When any `TempData["Create"|"Update"|"Delete"]` notification renders, `_Toaster.cshtml` (`lines 3, 12, 21`) loads `~/lib/jquery/dist/jquery.min.js` **a second time** after `<head>` already loaded jQuery 3.7.1 + jQuery UI 1.13.2 (`_Dashboard.cshtml:14–15`), overwriting `window.jQuery` (destroying jQuery UI plugins) and loading `toastr.min.js` twice.
- **Steps to Reproduce:** Inspect `_Dashboard.cshtml:11–20, 192, 299, 313–319` and `_Toaster.cshtml:1–26`.
- **Expected Behavior:** Consistent CSS/JS framework version (either AdminLTE 4 for Bootstrap 5 + `site.css`, or pure Bootstrap 5 layout), with jQuery and Toastr loaded exactly once in the layout.
- **Actual Behavior:** Broken Admin form select styling, broken utility spacing, broken navbar dropdowns, and clobbered jQuery plugins after any CRUD action.
- **Evidence:** `_Dashboard.cshtml:12` (`adminlte.min.css` = BS 4.6.1) + `line 16` (`bootstrap@5.3.2` JS) + `_Toaster.cshtml:3` (`<script src="~/lib/jquery/dist/jquery.min.js">`).
- **Business Impact:** Degraded visual layout and broken interactive widgets across the entire Admin backoffice.
- **Recommended Solution:** Remove `<script src="~/lib/jquery/...">` and duplicate `toastr.min.js` from `_Toaster.cshtml` (placing Toastr once in `_Customer.cshtml` and `_Dashboard.cshtml`), link `~/css/site.css` in `_Dashboard.cshtml`, and upgrade `_Dashboard.cshtml` to Bootstrap 5 CSS / AdminLTE 4 (or align `data-bs-toggle`).
- **Estimated Complexity:** Medium (3–4 hours)

---

## DB-002 — Destructive `DeleteBehavior.Cascade` Wipes Historical Financial Order Records (`OrderHeaders` & `OrderDetails`)

- **Issue ID:** `DB-002`
- **Title:** Destructive `DeleteBehavior.Cascade` on `OrderHeaders -> AspNetUsers`, `Products -> Categories`, and `OrderDetails -> Products` Wipes Financial History
- **Category:** Database (`Referential Integrity & Financial Auditability`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.DataAccess` (`ApplicationDbContext`, `Migrations`) & `TechStore.Services` (`CategoryService`, `ProductService`, `OrderService`)
- **Exact File Path:** `TechStore.DataAccess/Data/ApplicationDbContext.cs`, `TechStore.DataAccess/Migrations/ApplicationDbContextModelSnapshot.cs`, `TechStore.Services/Implementation/OrderService.cs`
- **Line Numbers:** `ApplicationDbContext.cs:16–109`; `ApplicationDbContextModelSnapshot.cs:724–758`; `OrderService.cs:159–171`
- **Description:**
  1. `OrderDetail -> Product` (`Snapshot:733`) and `Product -> Category` (`Snapshot:757`) default to `DeleteBehavior.Cascade`. Deleting a `Product` or `Category` cascades to **hard-delete `OrderDetails` rows from completed, paid historical customer orders**, leaving `OrderHeaders` with `TotalPrice > 0` and zero line items (corrupting sales reports `DashboardService.cs:98–109` and invoices)! Deleting a category also orphans all product `.webp` images on disk.
  2. `OrderHeader -> ApplicationUser` (`Snapshot:746`) uses `DeleteBehavior.Cascade`: if a customer invokes GDPR `DeletePersonalData` (`DeletePersonalData.cshtml.cs:90`), all their paid financial `OrderHeaders` and `OrderDetails` are permanently wiped.
  3. `OrderService.DeleteOrder` (`lines 159–171`) exposes hard deletion of paid/refunded orders to Admin UI (`DELETE /Admin/Order/Delete/{id}`).
- **Steps to Reproduce:** Inspect `ApplicationDbContextModelSnapshot.cs:724–758`, `DeletePersonalData.cshtml.cs:90`, and `OrderService.cs:159–171`.
- **Expected Behavior:** Financial records (`OrderHeaders`, `OrderDetails`) must be immutable/retained for accounting and tax compliance (`DeleteBehavior.Restrict` on `Product` and `Category` with soft-delete `IsArchived`, and `SetNull` / anonymized user link on `OrderHeader.ApplicationUserId`).
- **Actual Behavior:** Deleting a product, category, or user silently destroys historical paid order records in SQL Server.
- **Evidence:** `ApplicationDbContextModelSnapshot.cs:733, 746, 757` (`OnDelete(DeleteBehavior.Cascade)`).
- **Business Impact:** Irreversible loss of accounting, tax, and revenue history (`GetSalesReportAsync` top-product revenue drops retroactively when a product is deleted!).
- **Recommended Solution:** Change `OrderDetail -> Product`, `Product -> Category`, and `OrderHeader -> ApplicationUser` to `DeleteBehavior.Restrict` (making `ApplicationUserId` nullable with `SetNull` on user deletion after anonymizing PII), add `Product.IsArchived`, and replace `OrderService.DeleteOrder` with archive/soft-hide for non-draft orders.
- **Estimated Complexity:** Medium (4–5 hours including EF migration)

---

## PERF-001 — Full-Table Tracked Materialization on Every `ProductsController` Request & `502`-Query Synchronous N+1 Storm in `CategoryService`

- **Issue ID:** `PERF-001`
- **Title:** Full-Table Tracked Materialization (`SELECT *` + In-Memory Pagination) on Every `ProductsController` Request & `502`-Query N+1 Storm in `CategoryService.UpdateCategory`
- **Category:** Performance (`Database Query Efficiency & Memory Consumption`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.Api` (`ProductsController`), `TechStore.Services` (`ProductService`, `CategoryService`), `TechStore.DataAccess` (`GenericRepository`, `ProductRepository`)
- **Exact File Path:** `TechStore.Api/Controllers/ProductsController.cs`, `TechStore.DataAccess/Implementation/GenericRepository.cs`, `TechStore.Services/Implementation/CategoryService.cs`, `TechStore.DataAccess/Implementation/ProductRepository.cs`
- **Line Numbers:** `ProductsController.cs:40–52, 82–85, 146–156`; `GenericRepository.cs:24–35`; `CategoryService.cs:34–46`; `ProductRepository.cs:16–32`
- **Description:**
  1. **Full-Table RAM Load on Every Catalog Request:** `GenericRepository.GetAll` calls `.ToList()` **without `AsNoTracking()`** (`GenericRepository.cs:34`). `ProductsController.Get` (`line 40`) calls `_productService.GetAllProducts().Where(product => product.IsApproved)` and then sorts, counts, and `.Skip().Take()`s **in C# memory**! Every single `GET /api/products?page=1&pageSize=12` executes `SELECT * FROM Products INNER JOIN Categories` across the entire table and tracks every row in EF Core's ChangeTracker. The same flaw occurs in `GetByCategory` (`line 82`), `SearchFullText` when `q` is blank (`line 146`), and `OrderService.GetAllOrders()`.
  2. **N+1 Query Storm (`CategoryService.UpdateCategory`):** Renaming a category loads all products in that category (`CategoryService.cs:38`) and loops calling `_unitOfWork.Product.Update(product)` (`line 42`), which executes `_context.Products.FirstOrDefault(x => x.Id == product.Id)` (`ProductRepository.cs:18`) — firing **1 extra SQL `SELECT` per product** (`N + 2` synchronous round-trips; 500 products = 502 queries!).
- **Steps to Reproduce:** Trace `ProductsController.cs:40` -> `ProductService.cs:30` -> `GenericRepository.cs:24–35`, and `CategoryService.cs:38–44` -> `ProductRepository.cs:18`.
- **Expected Behavior:** Push `WHERE IsApproved = 1`, `ORDER BY`, `OFFSET`, and `FETCH NEXT` to SQL Server via `AsNoTracking()` + `GetPaginatedAsync`/`CountAsync`, and update `Products.SearchText` on category rename with a single set-based SQL `ExecuteUpdateAsync`.
- **Actual Behavior:** `O(N)` full-table memory allocation and entity tracking on every API page load, and `O(N)` SQL round-trips on category edits.
- **Evidence:** `GenericRepository.cs:34` (`return query.ToList();`) & `ProductsController.cs:40-52` (`.Skip((page - 1) * pageSize).Take(pageSize)` on `IEnumerable<Product>`).
- **Business Impact:** Rapid memory/GC pressure and linear latency degradation as catalog size grows beyond a few hundred products.
- **Recommended Solution:** Add a database-level `GetPagedApprovedProductsAsync(page, pageSize, categoryId, sortBy, sortDesc)` method using `AsNoTracking()`, and replace the loop in `CategoryService.UpdateCategory` with a single SQL update.
- **Estimated Complexity:** Low–Medium (2–3 hours)

---

## QA-002 — `ProductsControllerTests` Tests Dead `[NonAction]` Method While Core Auth, Checkout, Orders, Sellers, MVC & React SPA Have 0% Test Coverage

- **Issue ID:** `QA-002`
- **Title:** `ProductsControllerTests` Tests Dead `[NonAction]` Method While Real `SearchFullText`, Auth, Checkout, Orders, Sellers, MVC & React SPA Have 0% Test Coverage
- **Category:** QA & Automated Testing (`Test Suite Effectiveness & Coverage`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.Tests` & `TechStore.React`
- **Exact File Path:** `TechStore.Tests/Controllers/ProductsControllerTests.cs`, `TechStore.Api/Controllers/ProductsController.cs`, `TechStore.Tests/DataAccess/ApplicationDbContextTests.cs`, `TechStore.React/package.json`
- **Line Numbers:** `ProductsControllerTests.cs:103–128`; `ProductsController.cs:95–175`; `ApplicationDbContextTests.cs:14–21`
- **Description:**
  1. **Dead-Code Test Illusion:** `ProductsController.Search` (`lines 96–131`) is decorated with `[NonAction]` ("Kept for source compatibility with in-process callers") solely so `ProductsControllerTests.Search_FiltersByQueryTerm()` compiles and passes, while the actual live `GET /api/products/search` (`SearchFullText`, `lines 134–175`) has **0% test coverage**!
  2. **Massive Coverage Gaps:**
     - **8 of 10 API Controllers (0 tests):** `AuthController`, `AccountController`, `CartsController`, `OrdersController`, `ProductReviewsController`, `SellersController`, `WishlistController`, + `GlobalExceptionHandler`.
     - **10 of 13 Services + Background Job (0 tests):** `OrderService`, `OrderNotificationService`, `OTPService`, `TokenService`, `SellerService`, `ProductReviewService`, `WishlistService`, `DashboardService`, `HomeService`, `UserService`, `StockReservationCleanupService`.
     - **100% of `TechStore` MVC Controllers & Identity Pages:** `0` tests.
     - **100% of `TechStore.React`:** `0` unit, component, or Playwright/Cypress E2E tests (`vitest` / `@testing-library/react` / `@playwright/test` not configured).
  3. **Non-Relational `InMemory` DbContext (`ApplicationDbContextTests.cs:17`):** Uses `EF.InMemory`, which ignores FK cascades, unique indexes, SQL transactions, `ExecuteUpdateAsync`, and Full-Text Search — completely masking `DB-001` and `DB-002`.
- **Steps to Reproduce:** Inspect all 6 files in `TechStore.Tests/`, `ProductsController.cs:95–100`, and `TechStore.React/package.json:6–11`.
- **Expected Behavior:** Delete dead `[NonAction]` methods, test real HTTP pipelines with `WebApplicationFactory<Program>` (already referenced in `TechStore.Tests.csproj:16` but unused!) against a relational SQL Server / SQLite container, and configure Vitest + Playwright for `TechStore.React`.
- **Actual Behavior:** False sense of security from 35 unit tests covering < 15% of real business endpoints while critical bugs (`SEC-001`–`SEC-006`, `FE-001`, `DB-001`, `BE-004`) went undetected.
- **Evidence:** `ProductsController.cs:96`: `[NonAction] public ActionResult<IEnumerable<ProductDto>> Search(...)` called only by `ProductsControllerTests.cs:116`.
- **Business Impact:** Regressions in authentication, payments, stock reservations, and UI contracts ship completely undetected.
- **Recommended Solution:** Remove `[NonAction] Search`, build `WebApplicationFactory` API & MVC integration tests covering Auth/OTP, Checkout/Coupons, Order Lifecycle, and RBAC, switch DB tests to relational SQLite/SQL Server LocalDB/Testcontainers, and add Vitest + Playwright smoke suites for `TechStore.React`.
- **Estimated Complexity:** High (2–3 days)

---

## A11Y-001 — Off-Screen Closed `CartDrawer` Captures Keyboard `Tab` Focus Without `Escape` or Dialog Semantics + Disconnected `<label>`s & Unnamed Icon Buttons

- **Issue ID:** `A11Y-001`
- **Title:** Off-Screen Closed `CartDrawer` Captures Keyboard `Tab` Focus Without `Escape` or Dialog Semantics + Disconnected/Missing Form `<label>`s & Unnamed Icon Controls
- **Category:** Accessibility (`WCAG 2.1 Level A/AA — 1.3.1, 2.1.1, 2.1.2, 2.4.3, 3.3.2, 4.1.2`)
- **Severity:** `HIGH`
- **Confidence Level:** Confirmed (100% — Verified both in source code and live in browser on `http://localhost:5173`)
- **Affected Component:** `TechStore.React` (`CartDrawer.tsx`, `LoginPage.tsx`, `RegisterPage.tsx`, `AccountPage.tsx`, `CheckoutPage.tsx`, `Navbar.tsx`, `ProductsPage.tsx`, `ProductDetailsPage.tsx`) & `TechStore` MVC (`Cart/Summary.cshtml`, `Admin/Order/Details.cshtml`, `Login.cshtml`, `Register.cshtml`, `VerifyOTP.cshtml`)
- **Exact File Path:** `TechStore.React/src/components/CartDrawer.tsx` (+ 7 React & 6 MVC views)
- **Line Numbers:** `CartDrawer.tsx:15–150`; `LoginPage.tsx:68–127`; `RegisterPage.tsx:84–220`; `AccountPage.tsx:98–201`; `CheckoutPage.tsx:71–134`; `Cart/Summary.cshtml:114–141`; `Admin/Order/Details.cshtml:25–83`; `Login.cshtml:60`
- **Description:**
  1. **Live-Verified Off-Screen Focus Trap (`CartDrawer.tsx:23–26`):** When closed (`isOpen === false`), `CartDrawer` only applies CSS `translate-x-full` (`x: 1316.8`) without `inert`, `hidden`, `invisible`, or unmounting. Live keyboard `Tab` testing on `http://localhost:5173/` proved focus jumps off-screen into the invisible drawer (`x: 1628.8` unnamed close button, then `x: 1429.4` `"Login"` link) on every page! When open, `CartDrawer` lacks `role="dialog"`, `aria-modal="true"`, focus trapping, and `Escape` dismissal (`escapedClosedDrawer: false`) — even though `@headlessui/react` `<Dialog>` is already installed in `package.json:13`!
  2. **21+ Disconnected `<label>`s & 12+ Unlabeled Inputs:** Live browser click-testing on `/login` and `/register` confirmed clicking any `<label>` fails to focus its `<input>` (`focusedInputAfterClick: null`) because `htmlFor`/`id` are omitted across `LoginPage`, `RegisterPage`, `AccountPage`, `CheckoutPage`, MVC `Cart/Summary.cshtml`, and `Admin/Order/Details.cshtml`. Search (`Navbar.tsx:85`), Sort (`ProductsPage.tsx:82`), OTP inputs (`LoginPage.tsx:68`, `RegisterPage.tsx:84`, `VerifyOTP.cshtml:134`), and Review inputs (`ProductDetailsPage.tsx:237`) have **no `<label>` or `aria-label` at all**.
  3. **Keyboard-Inaccessible & Unnamed Icon Controls:** Password toggles in MVC `Login.cshtml:60` & `Register.cshtml:87, 97` are non-focusable `<i>` tags (and `products.js:33` Delete is `<a onClick=...>` without `href`), while password toggles, drawer close (`×`), cart `+/-`/remove, and quantity `+/-` buttons in both React and MVC lack `aria-label`.
- **Steps to Reproduce:** Open `http://localhost:5173/`, press `Tab` 5–6 times with `CartDrawer` closed (focus disappears off-screen right), open `CartDrawer` and press `Escape` (stays open), and click `"Email"` label on `/login` (input does not focus).
- **Expected Behavior:** Refactor `CartDrawer` using `@headlessui/react` `<Dialog>` (handling `inert`/unmount, focus trap, `Escape`, and `aria-modal`), associate every `<label htmlFor>` with `<input id>`, and convert all icon controls into `<button type="button" aria-label="...">`.
- **Actual Behavior:** Keyboard users lose visible focus into off-screen DOM elements, cannot dismiss drawers with `Escape`, cannot activate MVC password toggles via keyboard, and screen readers hear unlabeled `"button"` / `"edit text"` controls.
- **Evidence:** Live browser verification log in `PROJECT_AUDIT/evidence/logs/database-and-browser-audit-log.md` Section 3 & source inspection.
- **Business Impact:** Severe usability barrier for keyboard-only and assistive-technology users and legal/regulatory WCAG 2.1 AA non-compliance.
- **Recommended Solution:** Wrap `CartDrawer` in `@headlessui/react` `<Dialog>`, add `id`/`htmlFor` (or wrap `<input>` inside `<label>`) across all forms, add descriptive `aria-label` attributes to all icon buttons/selects/search inputs, and replace `<i class="toggle-password">` with `<button type="button">`.
- **Estimated Complexity:** Medium (4–6 hours)
