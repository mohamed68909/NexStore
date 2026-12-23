# Informational Observations (`INFORMATIONAL` — 3 Items)

These entries document verified positive engineering controls already in place alongside strategic architectural recommendations (not defects).

---

## SEC-018 — Positive Cryptographic, Parameterization & Anti-CSRF Controls + Opportunity for Nonce-Based CSP

- **Issue ID:** `SEC-018`
- **Title:** Positive Cryptographic, Parameterization & Anti-CSRF Controls + Opportunity for Nonce-Based CSP
- **Category:** Security (`Best-Practice Observation`)
- **Severity:** `INFORMATIONAL`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.Services` (`OTPService`, `ProductService`), `TechStore` MVC Controllers, `TechStore.React`
- **Exact File Path:** `TechStore.Services/Implementation/OTPService.cs`, `TechStore.Services/Implementation/ProductService.cs`, `TechStore/web.config`
- **Line Numbers:** `OTPService.cs:21–25, 41–52`; `ProductService.cs:48–65`; `web.config:9–34`
- **Description & Technical Explanation:**
  - **SQL Injection Defense Verified:** `ProductService.SearchProductsAsync` (`lines 48–65`) uses EF Core 9 `context.Database.SqlQuery<T>(FormattableString)`, which automatically parameterizes `{term}`, `{categoryId}`, `{skip}`, and `{pageSize}` as `SqlParameter`s — **no SQL injection vulnerability exists** in the raw SQL search queries.
  - **Cryptographic OTP Generation & Comparison Verified:** `OTPService` (`lines 23, 51`) uses `RandomNumberGenerator.GetInt32(0, 1_000_000)` (CSPRNG) and `CryptographicOperations.FixedTimeEquals` (constant-time comparison against timing side-channels).
  - **MVC Anti-CSRF Coverage on POST/DELETE:** Every `[HttpPost]` and `[HttpDelete]` action across Admin and Customer MVC controllers carries `[ValidateAntiForgeryToken]` (and `wwwroot/js/products.js` / `order.js` forward `RequestVerificationToken` headers).
  - **React Auto-Escaping:** Zero uses of `dangerouslySetInnerHTML` or `eval()` exist in `TechStore.React`.
  - **Improvement Opportunity:** Replacing `'unsafe-inline'` and `'unsafe-eval'` in `TechStore/web.config` with per-request CSP nonces (after migrating inline Razor `<script>` blocks to external JS modules) will provide strong defense-in-depth against XSS.
- **Steps to Reproduce:** N/A (architectural security review observation).
- **Expected Behavior / Actual Behavior:** Positive controls verified; CSP nonce adoption recommended for defense-in-depth.
- **Evidence:** `OTPService.cs:23, 51`; `ProductService.cs:48–65`.
- **Business Impact:** Solid foundational cryptographic and SQL-parameterization hygiene reduces remediation scope in those specific areas.
- **Recommended Solution:** Preserve existing parameterized queries and CSPRNG patterns while adopting CSP script nonces once inline Razor scripts are externalized.
- **Estimated Complexity:** Medium (3–4 hours for CSP nonces)

---

## DB-004 — Read-Committed Snapshot Isolation (`RCSI`), Automated Backup/PITR Runbook & Catalog Soft-Delete Pattern

- **Issue ID:** `DB-004`
- **Title:** Read-Committed Snapshot Isolation (`RCSI`), Automated Backup/PITR Runbook & Catalog Soft-Delete Pattern
- **Category:** Database (`Scalability & Operational Resilience Recommendation`)
- **Severity:** `INFORMATIONAL`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.DataAccess` (`ApplicationDbContext`) & SQL Server Operations
- **Exact File Path:** `TechStore.DataAccess/Data/ApplicationDbContext.cs`
- **Line Numbers:** `16–109`
- **Description & Technical Explanation:**
  - Under SQL Server's default `READ COMMITTED` locking isolation, exclusive (`X`) write locks during stock reservation (`UPDATE Products SET StockQuantity = ...`) block concurrent storefront catalog readers (`SELECT`s) unless `READ_COMMITTED_SNAPSHOT ON` (`RCSI`) is enabled on the database.
  - Adding an `IsArchived` (`IsDeleted`) boolean + global EF Core query filter (`HasQueryFilter(p => !p.IsArchived)`) on `Product` and `Category` allows retiring catalog items cleanly without deleting historical `OrderDetails` or breaking customer order history.
  - Defining a documented SQL Server Full + Differential + Transaction Log backup schedule with periodic restore drills ensures Point-in-Time Recovery (PITR) for financial order tables.
- **Steps to Reproduce:** N/A (database operational readiness review).
- **Expected Behavior / Actual Behavior:** Currently relies on hard deletes and default locking isolation without documented backup procedures.
- **Evidence:** `ApplicationDbContext.cs:16–109` (no `HasQueryFilter` or soft-delete columns; no `docs/backup-restore.md`).
- **Business Impact:** Improved read/write concurrency under checkout load and zero-data-loss operational recovery.
- **Recommended Solution:** Enable `ALTER DATABASE [TechStore] SET READ_COMMITTED_SNAPSHOT ON;` in a guarded migration, introduce `IsArchived` soft-delete for `Product`/`Category`, and document automated backup/PITR procedures.
- **Estimated Complexity:** Medium (4 hours)

---

## DEVOPS-004 — Dual-Frontend Architecture Consolidation Strategy (`TechStore` MVC vs `TechStore.Api` + `TechStore.React`)

- **Issue ID:** `DEVOPS-004`
- **Title:** Dual-Frontend Architecture Consolidation Strategy (`TechStore` MVC vs `TechStore.Api` + `TechStore.React`)
- **Category:** Architecture & DevOps (`Strategic Roadmap Observation`)
- **Severity:** `INFORMATIONAL`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** Solution-Wide (`TechStore`, `TechStore.Api`, `TechStore.React`)
- **Exact File Path:** `TechStore.sln`, `README.md`, `TechStore/`, `TechStore.Api/`, `TechStore.React/`
- **Line Numbers:** Solution-wide
- **Description & Technical Explanation:**
  - The repository currently maintains two overlapping customer storefronts (`TechStore` Razor MVC and `TechStore.React` SPA + `TechStore.Api`) with Asymmetric Feature Parity:
    - **Only in MVC:** Admin Dashboard, Sales Reports, Category CRUD, Product CRUD, Order Fulfillment, User Lock/Unlock, Coupons CRUD + Checkout Coupons, Seller Application Moderation, Review Moderation, OAuth (Google/Facebook).
    - **Only in API + React:** Customer Seller Center (application + product listing submission), Customer Wishlist, Customer Product Review submission, Full-Text Search UI.
  - Maintaining two separate authentication models (Cookies vs JWT), two checkout controllers, and two sets of customer views doubles security attack surface and QA maintenance effort.
- **Steps to Reproduce:** Compare controller routes across `TechStore/Areas/` and `TechStore.Api/Controllers/` + `TechStore.React/src/pages/`.
- **Expected Behavior / Actual Behavior:** Undocumented split architecture (`README.md` only mentions the MVC app and omits `TechStore.Api`, `TechStore.React`, and `TechStore.Tests`).
- **Evidence:** `README.md:50–59` vs repository project structure.
- **Business Impact:** Engineering velocity dilution and feature drift (e.g., coupons working in MVC but missing in React; seller submission in React but admin moderation only in MVC).
- **Recommended Solution:** Explicitly decide and document the target topology in `README.md`: either **(Option A)** complete the migration to `TechStore.Api` + `TechStore.React` (adding Admin routes to the SPA and retiring Customer Razor views) or **(Option B)** designate `TechStore` MVC purely as the internal Admin Backoffice while `TechStore.React` + `TechStore.Api` serves all Customer & Seller traffic over shared storage.
- **Estimated Complexity:** High (multi-sprint architectural roadmap)
