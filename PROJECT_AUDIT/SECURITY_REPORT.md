# Application Security Audit Report (`SECURITY_REPORT.md`)

**Audit Date:** 2026-11-17  
**Security Scorecard Rating:** **28 / 100**  
**Framework:** OWASP Top 10 (2021) + ASP.NET Core 9 / SPA Security Best Practices  
**Sensitive Data Handling:** All credentials, passwords, and signing keys encountered in configuration files are redacted (`[REDACTED]`).

---

## 1. Security Findings Classification Matrix

Per Phase 5 audit rules, every security finding is explicitly classified as a **Confirmed Vulnerability**, **Potential Vulnerability**, **Configuration Concern**, or **Security Best-Practice Recommendation**:

| ID | Severity | Classification | OWASP Category | Summary |
| :--- | :---: | :--- | :--- | :--- |
| `SEC-001` | **CRITICAL** | **Confirmed Vulnerability** | A07 Auth Failures | Unauthenticated 1-click Account Takeover (including Admin) via direct reset-token redirect in `ForgotPassword.cshtml.cs:73-77`. |
| `SEC-002` | **CRITICAL** | **Confirmed Vulnerability** | A07 Auth Failures | Unauthenticated email confirmation / OTP bypass via `DisplayConfirmAccountLink = true` in `RegisterConfirmation.cshtml.cs:64-75`. |
| `SEC-003` | **CRITICAL** | **Confirmed Vulnerability** | A01 / A04 | Arbitrary Stripe checkout discount injection via overposted `OrderHeader.DiscountAmount` (`CartController.cs:60`, `CartService.cs:108, 192`). |
| `SEC-004` | **CRITICAL** | **Confirmed Vulnerability** | A04 / A05 | Production payment bypass (`CreateOrderWithoutPayment`) active without `IsDevelopment()` guard when Stripe key uses default placeholder. |
| `SEC-005` | **CRITICAL** | **Confirmed Vulnerability** | A02 / A07 | Valid 41-byte JWT signing key & default Admin credentials committed in `appsettings.json` + infinite lockout-ignoring token renewal on `/api/auth/me`. |
| `SEC-006` | **CRITICAL** | **Confirmed Vulnerability** | A01 / A04 | Arbitrary file deletion via unsanitized `Product.Img` path in `DeleteOldImage` + unbounded `SKBitmap.Decode` decompression bomb OOM DoS. |
| `SEC-007` | **HIGH** | **Confirmed Vulnerability** | A07 Auth Failures | OTP concurrency race (ignored `_userManager.UpdateAsync` `IdentityResult`), unlimited resend attempt reset, and plaintext OTP storage in SQL. |
| `SEC-008` | **HIGH** | **Confirmed Vulnerability** | A03 Injection (XSS) | Stored XSS in Admin DataTables (`order.js`, `products.js`) and Customer/Admin `@Html.Raw` views, compounded by `'unsafe-inline'` CSP. |
| `SEC-009` | **HIGH** | **Confirmed Vulnerability** | A02 Crypto/Data | `/Admin/Order/GetData` serializes full `ApplicationUser` entities (`PasswordHash`, `SecurityStamp`, `OTPCode`) to JSON. |
| `SEC-010` | **HIGH** | **Confirmed Vulnerability** | A07 Auth Failures | Enrolled TOTP Authenticator 2FA completely bypassed in MVC login (`CheckPasswordSignInAsync` + direct `SignInAsync`) & unbound pre-auth query params. |
| `SEC-011` | **HIGH** | **Configuration Concern** | A04 / A05 | Missing rate limiting on `Register`/`ForgotPassword`, and missing `UseForwardedHeaders()` causing global 5-req/min DoS behind reverse proxies. |
| `SEC-012` | **HIGH** | **Potential Vulnerability** | A01 / A05 | Unvalidated external `SuccessUrl`/`CancelUrl` in `CheckoutDto` + wildcard `AllowedHosts: "*"` (`Request.Host`) poisoning Stripe callbacks. |
| `SEC-013` | **HIGH** | **Confirmed Vulnerability** | A06 Vulnerable Deps | Critical CVE (`System.Text.Encodings.Web` `GHSA-ghhp-997w-qr28`), High CVEs (`Mvc.ViewFeatures 2.1.2`, `MailKit 4.10.0`, 6 High npm advisories). |
| `SEC-014` | **HIGH** | **Configuration Concern** | A02 / A05 | Production `GlobalExceptionHandler` leaks raw `exception.Message`; `EmailSender` uses `SecureSocketOptions.Auto` (STARTTLS stripping risk). |
| `FE-005` | **HIGH** | **Potential Vulnerability** | A07 Auth Failures | Dual `localStorage` 7-day JWT storage (XSS token exfiltration risk) + `refreshUser()` token desync. |
| `SEC-015` | **MEDIUM** | **Confirmed Vulnerability** | A01 Access Control | State-changing `GET /Customer/Cart/CancelCheckout` (CSRF), sequential order ID enumeration, unauthenticated notification trigger & missing Seller role attribute. |
| `SEC-016` | **MEDIUM** | **Configuration Concern** | A05 / A07 | Explicit account enumeration messages + missing `CookieSecurePolicy.Always`, API HSTS, `X-Content-Type-Options`, `frame-ancestors`, and `Referrer-Policy`. |
| `SEC-017` | **LOW** | **Configuration Concern** | A06 / Privacy | Publicly served legacy `/shoppingcart/index.html` (jQuery 3.2.1 / BS 4.0.0 CVEs), missing CDN SRI hashes, missing `noopener`, public reviewer full names. |
| `SEC-018` | **INFO** | **Best-Practice Recommendation** | Defense-in-Depth | Verified positive controls (parameterized SQL, CSPRNG + `FixedTimeEquals` OTP, MVC anti-forgery, React auto-escaping) + recommendation for CSP nonces. |

---

## 2. OWASP Top 10 Coverage Summary

1. **A01 — Broken Access Control:** Critical overposting discount manipulation (`SEC-003`), arbitrary file deletion (`SEC-006`), open redirect checkout URLs (`SEC-012`), CSRF on `GET CancelCheckout` (`SEC-015`), missing `[Authorize(Roles = SD.SellerRole)]` on seller endpoints (`SEC-015`), and `OrdersController` returning `401` instead of uniform `404`/`403` (`FE-005`). *(Positive: Customer cart/wishlist/order mutations validate `userId` ownership in services.)*
2. **A02 — Cryptographic & Sensitive Data Failures:** Committed valid-length JWT placeholder secret (`SEC-005`), `PasswordHash`/`OTPCode` leaked in `/Admin/Order/GetData` (`SEC-009`), plaintext OTPs in `AspNetUsers` (`SEC-007`), and `SecureSocketOptions.Auto` SMTP (`SEC-014`). *(Positive: `OTPService` uses `RandomNumberGenerator` and `CryptographicOperations.FixedTimeEquals`.)*
3. **A03 — Injection (SQLi & XSS):**
   - **SQL Injection:** **Clean.** `ProductService.SearchProductsAsync` uses EF Core `SqlQuery<T>(FormattableString)` which parameterizes all inputs (`SEC-018`).
   - **Cross-Site Scripting (XSS):** **Vulnerable (`SEC-008`).** Unescaped DataTables columns in `order.js`/`products.js` and unsanitized `@Html.Raw` in Razor views allow Customer/Seller -> Admin stored XSS. React SPA has zero `dangerouslySetInnerHTML`.
4. **A04 — Insecure Design:** Unguarded production payment bypass (`SEC-004`), unbounded SkiaSharp image decompression (`SEC-006`), unlimited coupon multi-redemption (`BE-003`), and missing Stripe webhooks (`BE-001`).
5. **A05 — Security Misconfiguration:** Wildcard `AllowedHosts: "*"` (`SEC-012`), raw `exception.Message` in API `500` responses (`SEC-014`), `'unsafe-inline'` + `'unsafe-eval'` CSP without `nosniff`/`frame-ancestors` (`SEC-016`), missing `<UserSecretsId>` (`DEVOPS-002`), and proxy-unaware rate limiting (`SEC-011`).
6. **A06 — Vulnerable & Outdated Components:** `Microsoft.AspNetCore.Mvc.ViewFeatures 2.1.2`, `MailKit 4.10.0`, unused `EF.Sqlite`, 6 High npm advisories (`SEC-013`), and static `jQuery 3.2.1` in `wwwroot/shoppingcart` (`SEC-017`).
7. **A07 — Identification & Authentication Failures:** Unauthenticated `ForgotPassword` ATO (`SEC-001`), `RegisterConfirmation` OTP bypass (`SEC-002`), perpetual `/api/auth/me` JWT minting ignoring lockouts (`SEC-005`), OTP concurrency bypass (`SEC-007`), bypassed TOTP 2FA (`SEC-010`), and divergent Identity options between MVC (`RequireConfirmedAccount = true`, `RequireUniqueEmail = true`) and API (`TechStore.Api/Program.cs:46-53` omits both!).
8. **A08 / A09 / A10 — Integrity, Logging & SSRF:** Missing CDN SRI hashes (`SEC-017`); swallowed exceptions in `OTPService` and `Console.WriteLine` in `DbInitializer` (`SEC-014`, `DEVOPS-003`); **no SSRF vulnerabilities found** (no server-side fetching of user-supplied URLs).

---

## 3. Immediate Security Remediation Priorities
1. **Disable direct token redirects/links immediately (`SEC-001`, `SEC-002`):** Fix `ForgotPassword.cshtml.cs` and `RegisterConfirmation.cshtml.cs` before any network exposure.
2. **Close checkout financial bypasses (`SEC-003`, `SEC-004`):** Bind checkout to a shipping DTO, zero `DiscountAmount` before coupon checks, and gate `CreateOrderWithoutPayment` behind `IsDevelopment()`.
3. **Harden secrets, JWT lifecycle & image paths (`SEC-005`, `SEC-006`):** Purge default secrets/passwords from `appsettings.json`, stop minting tokens on `/api/auth/me`, validate `SecurityStamp` + lockout, canonicalize `DeleteOldImage`, and cap image dimensions before `SKBitmap.Decode`.
4. **Eliminate Stored XSS & PII/Hash Exposure (`SEC-008`, `SEC-009`):** Project `/Admin/Order/GetData` to a safe DTO, add `$.fn.dataTable.render.text()`, and remove/sanitize `@Html.Raw`.
