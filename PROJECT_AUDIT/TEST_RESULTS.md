# Consolidated QA & Automated Testing Report (`TEST_RESULTS.md`)

**Audit Date:** 2026-11-17  
**QA Scorecard Rating:** **34 / 100**

---

## 1. Executive Summary of Executed Verification Suites

| Suite / Tool | Scope | Status | Executed | Passed | Failed | Warnings / Vulnerabilities | Detailed Report |
| :--- | :--- | :---: | :---: | :---: | :---: | :--- | :--- |
| `dotnet build` | 7 `.NET 9` Projects | **PASSED** | 7 projects | 7 | 0 | 2 `NU1902` warnings | [`build-results.md`](./test-results/build-results.md) |
| `dotnet test` (xUnit) | `TechStore.Tests` | **FAILED** | 35 tests | 34 | **1** | `FluentAssertions` v8 license warning | [`backend-tests.md`](./test-results/backend-tests.md) |
| `oxlint` (`npm run lint`) | `TechStore.React` (31 files) | **WARNINGS** | 31 files | 31 | 0 | 7 React hook / Fast Refresh warnings | [`frontend-tests.md`](./test-results/frontend-tests.md) |
| `tsc -b --noEmit` | `TechStore.React` | **PASSED** | All TS/TSX | — | 0 | `strict` mode disabled | [`frontend-tests.md`](./test-results/frontend-tests.md) |
| `vite build` | `TechStore.React` | **PASSED** | 1,976 modules | 1,976 | 0 | Single `418 kB` unsplit chunk + hardcoded `localhost` | [`build-results.md`](./test-results/build-results.md) |
| NuGet CVE Audit | `TechStore.sln` | **VULNERABLE** | 7 projects | — | — | 1 Critical, 7 High, 3 Moderate, 2 Low advisories | [`raw-build-test-audit-output.md`](./evidence/test-outputs/raw-build-test-audit-output.md) |
| `npm audit --omit=dev` | `TechStore.React` | **VULNERABLE** | `package-lock.json` | — | — | 6 High advisories | [`raw-build-test-audit-output.md`](./evidence/test-outputs/raw-build-test-audit-output.md) |
| Live Browser UI Audit | `http://localhost:5173` | **DEFECTS FOUND** | 7 routes/states | 0 clean | 7 | Console `502` unhandled rejections, `56px` mobile crush, off-screen focus trap | [`e2e-tests.md`](./test-results/e2e-tests.md) |
| React Unit / E2E Tests | `TechStore.React` | **MISSING** | 0 | 0 | 0 | No Vitest/Jest/Playwright/Cypress configured | [`frontend-tests.md`](./test-results/frontend-tests.md) |

---

## 2. Summary of Failed Automated Tests
1. **`CartServiceTests.IncrementItem_WhenValid_IncreasesCountAndReturnsNewCount` (`QA-001` — CRITICAL):**
   - **Location:** `TechStore.Tests/Services/CartServiceTests.cs:154`
   - **Error:** `Expected result to be 4, but found 0 (difference of -4).`
   - **Root Cause:** `CartService.IncrementItem` (`CartService.cs:304`) now requires `cart.Product != null && cart.Product.IsApproved && cart.Count < cart.Product.StockQuantity`, while the test fixture leaves `cart.Product = null`.

---

## 3. Major QA & Testing Findings
- **`QA-001` (CRITICAL):** Broken unit test suite (`dotnet test` exits `1`) due to unexecuted tests after modifying `CartService` stock validation.
- **`QA-002` (HIGH):** `ProductsControllerTests.Search_FiltersByQueryTerm` tests an unreachable `[NonAction]` method while leaving live `SearchFullText`, 80% of API controllers, 77% of services, 100% of MVC controllers/Identity pages, and 100% of `TechStore.React` completely untested; `ApplicationDbContextTests` uses `EF.InMemory`, masking SQL Server Full-Text and cascade failures (`DB-001`).
- **`QA-003` (LOW):** `FluentAssertions 8.4.0` commercial-license warning on test execution, deprecated `X.PagedList.Mvc.Core` & `xunit 2.9.2` packages, and shallow status-code-only controller assertions (`CategoriesControllerTests` missed `FE-001`).

---

## 4. Transparent Statement of Untested Runtime Areas
In strict compliance with Audit Rules #4, #10, and #11, **no untested workflow is marked as passed**:
- **Live SQL Server Execution of `TechStore` MVC & `TechStore.Api`:** Not started because both `Program.cs` entry points unconditionally execute `_context.Database.MigrateAsync()` against `(localdb)\MSSQLLocalDB` (`IsFullTextInstalled = 0`, 9 pending migrations), which would partially apply DDL and corrupt the user's database (`DB-001`).
- **Live External Integrations (Stripe Checkout Sessions / Refunds, Google & Facebook OAuth, Gmail SMTP Delivery):** Configured with placeholder keys (`YOUR_*`) in `appsettings.json`; verified via exhaustive static control-flow and SDK contract analysis.
