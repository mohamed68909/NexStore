# Actionable Remediation & Priority Execution Plan (`PRIORITY_PLAN.md`)

**Audit Date:** 2026-11-17  
**Total Tracked Items:** `57` actionable defects (`11` Critical, `22` High, `18` Medium, `6` Low) + `3` strategic recommendations

---

## 1. Phased Remediation Roadmap

### Tier 1 — Immediate (P0: Critical Security, Financial Integrity & Database Blockers)
*Target Window: Before any network/staging exposure (Days 1–3)*

| Order | Issue IDs | Fix Summary | Why Ordered Here (Dependencies) |
| :---: | :--- | :--- | :--- |
| **1.1** | `SEC-001`, `SEC-002` | Email reset links instead of redirecting with reset token in `ForgotPassword.cshtml.cs`; disable `DisplayConfirmAccountLink` in `RegisterConfirmation.cshtml.cs`. | Zero-dependency emergency fix closing unauthenticated Admin/User Account Takeover and email bypass. |
| **1.2** | `SEC-003`, `SEC-004` | Bind MVC checkout to a narrow shipping DTO, explicitly zero `DiscountAmount` at the top of `ApplyCoupon`, and guard `CreateOrderWithoutPayment` behind `IsDevelopment()`. | Closes arbitrary Stripe discount injection and free-order production bypass before touching payment refactoring. |
| **1.3** | `SEC-005`, `DEVOPS-002` | Clear secrets/passwords from `appsettings.json`, run `dotnet user-secrets init`, enforce startup entropy/placeholder checks, stop minting JWTs on `GET /api/auth/me`, and check `IsLockedOutAsync` + `SecurityStamp`. | Establishes trusted authentication baseline required by all downstream API & RBAC fixes. |
| **1.4** | `SEC-006` | Read old `Img` path from DB (never form input), enforce `Path.GetFullPath` containment in `DeleteOldImage`, and validate `codec.Info.Width`/`Height` (`<= 4096`) before `SKBitmap.Decode`. | Closes arbitrary file deletion and image decompression bomb OOM DoS before opening media serving. |
| **1.5** | `DB-001`, `DB-002` | Guard `CREATE FULLTEXT CATALOG/INDEX` with `IF FULLTEXTSERVICEPROPERTY('IsFullTextInstalled') = 1`, add `LIKE` fallback in `SearchProductsAsync`, resolve converging FK cascade paths (`DeleteBehavior.Restrict`), and stop `DbInitializer` from swallowing migration errors. | **Unblocks local/CI SQL Server migrations**, which is a hard prerequisite for running live integration/E2E tests! |
| **1.6** | `QA-001` | Update `CartServiceTests.IncrementItem_WhenValid...` with a valid `Product` (`IsApproved = true`, `StockQuantity = 10`) so `dotnet test` turns green (`Exit Code 0`). | Restores baseline test suite green status prior to CI setup (`DEVOPS-001`). |

---

### Tier 2 — High Priority (P1: Major Functional Failures, Payment Webhooks & XSS/CVE Hardening)
*Target Window: Sprint 1 (Days 4–8)*

| Order | Issue IDs | Fix Summary | Dependencies |
| :---: | :--- | :--- | :--- |
| **2.1** | `FE-001`, `FE-003`, `BE-004` | Standardize `/api/categories` DTO response (unblocking `/products` & `/seller`), normalize error strings in React `toast.error()` + add `ErrorBoundary`, and fix `StartProccess` -> `StartProcess` in `Admin/Order/Details.cshtml:149`. | Immediately restores broken Catalog, Seller Center, and Admin Order Fulfillment workflows. |
| **2.2** | `FE-002` | Add `app.UseStaticFiles()` + shared media root in `TechStore.Api`, add `/Images` proxy in `vite.config.ts`, and replace hardcoded `http://localhost:5292` with `import.meta.env`-driven helper. | Depends on `SEC-006` safe image validation/deletion. |
| **2.3** | `BE-001`, `BE-002`, `BE-003` | Implement signature-verified `POST /api/webhooks/stripe`; decouple Stripe async HTTP calls from SQL `Products` write locks; fix `ConfirmOrderPayment` (`PaymentDate` overwrite & targeted cart cleanup); expire Stripe sessions in `OrderService.CancelOrder` & block cancelling `Shipped` orders; add coupon usage limits + API/React coupon support. | Depends on `SEC-003`/`SEC-004` checkout DTO cleanup. |
| **2.4** | `SEC-008`, `SEC-009`, `SEC-013`, `SEC-014` | Project `/Admin/Order/GetData` to safe DTO (`no PasswordHash/OTPCode`), add `$.fn.dataTable.render.text()` + sanitize/remove `@Html.Raw`, remove `Mvc.ViewFeatures 2.1.2` & upgrade `MailKit` + `npm audit fix`, mask prod `500` details, and enforce `SecureSocketOptions.StartTls`. | Eliminates Customer/Seller -> Admin XSS escalation chain and dependency CVEs. |
| **2.5** | `SEC-007`, `SEC-010`, `SEC-011`, `SEC-012`, `FE-004`, `FE-005`, `FE-006` | Hash OTPs & check `IdentityResult.Succeeded`; enforce TOTP 2FA & session-bound pre-auth; add `UseForwardedHeaders()` + registration rate limits; validate Stripe callback origins; add unverified-login OTP recovery screen in React; fix `refreshUser` token sync, `403` vs `401` order check, post-Stripe cart refresh, and `[Phone]` `""` normalization. | Depends on `SEC-005` auth baseline. |
| **2.6** | `PERF-001`, `BE-005`, `BE-006`, `UX-001`, `A11Y-001` | Push `ProductsController` pagination/filtering to SQL (`AsNoTracking`), fix `CategoryService` N+1 update, remove manual `UnitOfWork.Dispose()`, tighten verified review & unique cart rules, fix `_Dashboard.cshtml` BS4/BS5 & duplicate jQuery conflict, and wrap `CartDrawer` in `@headlessui/react` `<Dialog>` + connect all `<label htmlFor>`s. | Prepares stable, accessible UI and performant API for automated QA suites. |

---

### Tier 3 — Medium Priority (P2: Reliability, Mobile UX, Indexing, CI/CD & Test Automation)
*Target Window: Sprint 2 (Days 9–15)*

1. **CI/CD, Containers & Automated Integration/E2E Suites (`DEVOPS-001`, `QA-002`):** Add `.github/workflows/ci.yml` (`dotnet build`, relational `dotnet test`, `npm run lint`, `npm run build`, vulnerability gates), `docker-compose.yml` (SQL Server Developer/Express-Advanced with Full-Text Search), `/health` endpoints, `WebApplicationFactory` integration tests, and Playwright E2E smoke tests. *(Depends on `DB-001` and `QA-001`.)*
2. **Backend Validation, Error Pages & Marketplace Polish (`SEC-015`, `SEC-016`, `BE-007`–`BE-010`, `DB-003`):** Add `ModelState.IsValid` + shipping `[Required]` + `Price > 0` checks, implement `/Home/Error` + `Error.cshtml`, standardize store currency (`EGP` vs `USD`), batch `StockReservationCleanupService`, and add composite/filtered SQL indexes + `CHECK` constraints.
3. **Frontend & Mobile UX / Contrast Remediation (`FE-007`–`FE-009`, `UX-002`, `UX-003`, `PERF-002`, `PERF-003`, `A11Y-002`, `A11Y-003`):** Fix mobile `/products` filter (`flex-col sm:flex-row`), add `AbortController` + API error/retry banners, load jQuery/Toastr in `_Customer.cshtml`, remove `.text-start` RTL override in `site.css`, add Admin Logout button, lazy-load React routes (`React.lazy`), fix WCAG contrast ratios, restore `:focus-visible` rings, and add `alt` attributes + single `<main>` landmarks.

---

### Tier 4 — Low Priority (P3: Code Hygiene, Strict Typing, Licensing & Architectural Roadmap)
*Target Window: Sprint 3 (Ongoing Polish)*

1. **Code & Asset Hygiene (`SEC-017`, `BE-011`, `FE-010`, `UX-004`, `QA-003`, `DEVOPS-003`):** Enable `"strict": true` in TypeScript, resolve 7 `oxlint` warnings, fix `/favicon.svg`, unify **TechStore** branding & dynamic `<title>`, add namespaces to `IProductService`/`CartController`, add `[PersonalData]` on `ApplicationUser`, delete orphaned root `Areas/` & `wwwroot/shoppingcart/` & `publish_output*.zip` files, and resolve `FluentAssertions` v8 licensing (`Shouldly` or `7.x` MIT).
2. **Strategic Consolidation (`SEC-018`, `DB-004`, `DEVOPS-004`):** Enable SQL `READ_COMMITTED_SNAPSHOT`, document DB backup/PITR drills, adopt CSP nonces, and consolidate the dual MVC/React storefront architecture.
