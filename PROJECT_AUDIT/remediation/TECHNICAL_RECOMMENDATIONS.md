# Architectural & Technical Recommendations (`TECHNICAL_RECOMMENDATIONS.md`)

This document outlines clean, idiomatic engineering patterns for addressing structural issues across `TechStore` without rewriting business logic unnecessarily.

---

## 1. Payment & Inventory Saga Architecture (`BE-001`, `BE-002`, `SEC-003`, `SEC-004`)
- **Decouple External HTTP from Database Transactions:**
  1. **Step 1 (Local SQL Transaction, < 10ms):** Validate cart items, atomically decrement `Products.StockQuantity` (`WHERE StockQuantity >= @count`), reserve coupon usage, insert `OrderHeader` (`Status = Pending`, `ReservationStatus = Reserved`) + `OrderDetails`, and `CommitAsync()`.
  2. **Step 2 (External Async I/O, No DB Locks Held):** Call `await CouponService.CreateAsync(...)` and `await SessionService.CreateAsync(...)` passing deterministic `RequestOptions { IdempotencyKey = ... }`. If Stripe throws, invoke `await ReleaseReservationAsync(orderId)` + delete any created Stripe coupon.
  3. **Step 3 (Fast SQL Update):** Save `SessionId` via `ExecuteUpdateAsync`.
- **Authoritative Stripe Webhooks:**
  - Expose `POST /api/webhooks/stripe` reading raw `Request.Body` and validating `Stripe-Signature` via `EventUtility.ConstructEvent(json, sigHeader, webhookSecret)`.
  - Handle `checkout.session.completed` / `checkout.session.async_payment_succeeded` -> `ConfirmOrderPaymentAsync(orderId)` + `NotifyPaymentConfirmedAsync(orderId)`.
  - Handle `checkout.session.expired` -> `ReleaseReservationAsync(orderId)`.
- **Targeted Cart Cleanup:** Delete only cart items matching the confirmed order's `ProductId`s (or decrement by purchased `Count`) rather than wiping the user's entire `ShoppingCarts` table.

---

## 2. Authentication, JWT & MFA Hardening (`SEC-001`, `SEC-005`, `SEC-007`, `SEC-010`, `FE-005`)
- **Access + Refresh Token Architecture for `TechStore.Api` & `TechStore.React`:**
  - Reduce JWT access-token lifetime from **7 days** to **15 minutes** and hold it **in memory** inside `AuthContext` (eliminating `localStorage` XSS persistence).
  - Issue a cryptographically random 256-bit refresh token stored hashed (SHA-256) in a `RefreshTokens` table and delivered in an `HttpOnly; Secure; SameSite=Strict; Path=/api/auth` cookie with rotation and reuse detection.
  - Validate `SecurityStamp` and lockout state when refreshing tokens, and remove token minting from `GET /api/auth/me`.
- **Atomic Hashed OTP Verification:**
  - Store `HMACSHA256(secret, $"{userId}:{purpose}:{otp}")` in `AspNetUsers.OTPCode`.
  - Consume OTPs atomically via a single SQL statement (`ExecuteUpdateAsync` checking `OTPExpiry > UtcNow && OTPFailedAttempts < 5`) or check `IdentityResult.Succeeded` on `_userManager.UpdateAsync(user)`.

---

## 3. Unified Data Access & Relational Migration Resilience (`DB-001`, `DB-002`, `BE-005`, `PERF-001`)
- **LocalDB / Express Full-Text Search Compatibility:**
  - Guard migration SQL with `IF FULLTEXTSERVICEPROPERTY('IsFullTextInstalled') = 1` so LocalDB and SQL Express environments migrate cleanly without `Msg 7609`.
  - Cache `bool isFullTextAvailable` at startup (or check `FULLTEXTSERVICEPROPERTY`) in `ProductService.SearchProductsAsync`, using `FREETEXTTABLE` when available and parameterized `WHERE p.IsApproved = 1 AND p.SearchText LIKE '%' + @term + '%'` as an automatic fallback.
- **Eliminate Split-Brain Persistence:**
  - Remove `IDisposable` from `UnitOfWork` (letting ASP.NET Core DI manage `ApplicationDbContext` disposal).
  - Make `ApplicationDbContext` non-nullable in services and push all filtering, sorting, and pagination (`AsNoTracking().Where(...).OrderBy(...).Skip(...).Take(...)`) to SQL Server.
- **Preserve Financial History (`DeleteBehavior.Restrict` + Soft Delete):**
  - Add `bool IsArchived` on `Product` and `Category`, switch `OrderDetail -> Product`, `Product -> Category`, and `OrderHeader -> ApplicationUser` to `DeleteBehavior.Restrict` / `SetNull`, and forbid hard-deleting paid orders.

---

## 4. Shared Media Hosting & React SPA Resilience (`FE-001`, `FE-002`, `FE-003`, `A11Y-001`)
- **Media Storage Unification:** Point both hosts (in local dev) to a shared configurable `MediaStorage:RootPath` (or Azure Blob / S3 in production), register `app.UseStaticFiles()` on `TechStore.Api`, proxy `/Images` in `vite.config.ts`, and resolve image URLs via a single `resolveMediaUrl(path)` helper reading `import.meta.env.VITE_MEDIA_BASE_URL`.
- **API Contract Consistency:** Standardize all `TechStore.Api` controllers on typed DTO return values (`ActionResult<IReadOnlyList<CategoryDto>>`) and RFC 9457 `ProblemDetails` for errors (masking internal `exception.Message` in Production), paired with an OpenAPI TypeScript client generator (`openapi-typescript`) so backend/frontend shape drift (`FE-001`) becomes a compile-time error!
- **Accessible Interactive Primitives:** Leverage the already-installed `@headlessui/react` package (`<Dialog>` for `CartDrawer` and mobile Filters, `<Menu>` for Navbar user dropdown) to gain WCAG-compliant focus trapping, `inert` background handling, `Escape` dismissal, and ARIA attributes out of the box.

---

## 5. CI/CD & Relational QA Pipeline (`DEVOPS-001`, `QA-002`)
- Create `.github/workflows/ci.yml` running on every push and PR:
  1. `dotnet restore && dotnet build TechStore.sln --configuration Release -warnaserror:NU1903,NU1904`
  2. `dotnet test TechStore.sln --configuration Release` (against a SQL Server service container or SQLite relational provider — replacing `EF.InMemory`)
  3. `cd TechStore.React && npm ci && npm run lint && npx tsc -b --noEmit && npm run build`
  4. Playwright smoke suite testing Register -> OTP -> Login -> Catalog Browse -> Add to Cart -> Checkout Session Creation.
