# Low Severity Issues (`LOW` — 6 Issues)

---

## SEC-017 — Publicly Served Legacy Demo HTML with Vulnerable JS Libraries, Missing CDN SRI Hashes, Missing `noopener`, and Full Name Exposure in Reviews

- **Issue ID:** `SEC-017`
- **Title:** Publicly Served Legacy Demo HTML with Vulnerable JS Libraries, Missing CDN SRI Hashes, Missing `noopener`, and Full Name Exposure in Reviews
- **Category:** Security (`Security Hygiene & Supply Chain`)
- **Severity:** `LOW`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` (`wwwroot/shoppingcart`, Shared Layouts), `TechStore.React` (`RootLayout.tsx`), `TechStore.Api` (`ProductReviewsController`)
- **Exact File Path:** `TechStore/wwwroot/shoppingcart/index.html`, `TechStore/Views/Shared/_Dashboard.cshtml`, `TechStore/Views/Shared/_Customer.cshtml`, `TechStore.React/src/layouts/RootLayout.tsx`, `TechStore.Api/Controllers/ProductReviewsController.cs`
- **Line Numbers:** `shoppingcart/index.html:1–134`; `_Dashboard.cshtml:14–19, 314–318`; `RootLayout.tsx:64`; `ProductReviewsController.cs:40`
- **Description:**
  1. `TechStore/wwwroot/shoppingcart/index.html` is an unused static template publicly reachable at `/shoppingcart/index.html` that loads vulnerable **jQuery 3.2.1** (CVE-2019-11358, CVE-2020-11022/11023) and **Bootstrap 4.0.0** (CVE-2018-14040/14042).
  2. External `<script>` and `<link>` tags across `_Dashboard.cshtml`, `_Customer.cshtml`, `_Layout.cshtml`, and `_Toaster.cshtml` omit Subresource Integrity (`integrity="sha384-..." crossorigin="anonymous"`) and use protocol-relative `//` URLs (`_Dashboard.cshtml:18–19, 314–315`).
  3. `TechStore.React/src/layouts/RootLayout.tsx:64` renders `<a href="https://github.com/..." target="_blank">` without `rel="noopener noreferrer"` (leaking full `Referer` URLs).
  4. `ProductReviewsController.cs:40` exposes full `review.ApplicationUser.Name` publicly on unauthenticated `GET /api/products/{id}/reviews`.
- **Steps to Reproduce:** Inspect `TechStore/wwwroot/shoppingcart/index.html:130–133`, `_Dashboard.cshtml:14–19`, `RootLayout.tsx:64`, and `ProductReviewsController.cs:40`.
- **Expected Behavior:** Remove unused static demos from `wwwroot`; enforce `https://` + SRI hashes on all CDN assets; include `rel="noopener noreferrer"` on external links; format public reviewer names as display aliases (`FirstName L.`).
- **Actual Behavior:** Outdated demo assets are served publicly, CDN scripts lack integrity verification, and full account names are returned publicly.
- **Evidence:** Direct code inspection at cited file/line locations.
- **Business Impact:** Increased client-side supply-chain attack surface and minor customer privacy leakage.
- **Recommended Solution:** Delete `wwwroot/shoppingcart/`, `wwwroot/js/demo.js`, and `wwwroot/js/pages/dashboard*.js`; add `https://` + SRI attributes to all CDN tags; add `rel="noopener noreferrer"`; mask reviewer last names.
- **Estimated Complexity:** Low (1–2 hours)

---

## BE-011 — Global-Namespace Types, Inconsistent Namespace Conventions, Unused DI Dependencies & Anonymous `Session.Clear()`

- **Issue ID:** `BE-011`
- **Title:** Global-Namespace Types, Inconsistent Namespace Conventions, Unused DI Dependencies & Anonymous `Session.Clear()`
- **Category:** Backend (`Code Quality & Maintainability`)
- **Severity:** `LOW`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.Services` (`IProductService`, `UserService`), `TechStore` (`CartController`, `ShoppingCartViewComponent`, Identity Pages)
- **Exact File Path:** `TechStore.Services/Interface/IProductService.cs`, `TechStore/Areas/Customer/Controllers/CartController.cs`, `TechStore.Services/Implementation/UserService.cs`, `TechStore/ViewComponents/ShoppingCartViewComponent.cs`
- **Line Numbers:** `IProductService.cs:5`; `CartController.cs:12`; `UserService.cs:12, 17, 33–36`; `ShoppingCartViewComponent.cs:34–38`
- **Description:**
  1. Both `IProductService` (`IProductService.cs:5`) and MVC `CartController` (`CartController.cs:12`) omit a `namespace` declaration, placing them in the global C# namespace.
  2. Namespaces across `TechStore` vary inconsistently between `TechStore.Areas.*`, `TechStore.Area.*` (`ManageNavPages.cs:8`), and `TechStore.Web.Areas.*` (`HomeController.cs:9`, `ForgotPassword.cshtml.cs:18`).
  3. `UserService` (`lines 12, 17`) injects `IConfiguration _configuration` without ever reading it (despite a stale comment claiming lockout duration is read from config).
  4. `ShoppingCartViewComponent.InvokeAsync` (`line 36`) calls `HttpContext.Session.Clear()` on **every** anonymous page render, wiping any future anonymous session state (e.g., guest preferences or coupons).
- **Steps to Reproduce:** Inspect `IProductService.cs:1–15`, `CartController.cs:1–15`, `UserService.cs:12–38`, and `ShoppingCartViewComponent.cs:34–38`.
- **Expected Behavior:** All types belong to consistent project-aligned namespaces; unused constructor dependencies are removed; `ShoppingCartViewComponent` removes only `SD.SessionKey` rather than clearing the entire session.
- **Actual Behavior:** Global namespace pollution, dead injected fields, and full session wipes on anonymous requests.
- **Evidence:** Direct code inspection at cited lines.
- **Business Impact:** Reduced maintainability, forced fully qualified type names (`TechStore.Services.Implementation.ProductService` in `Program.cs`), and accidental session state loss for anonymous features.
- **Recommended Solution:** Add `namespace TechStore.Services.Interfaces` to `IProductService` and `namespace TechStore.Areas.Customer.Controllers` to `CartController`, remove unused `_configuration` from `UserService`, and replace `HttpContext.Session.Clear()` with `HttpContext.Session.Remove(SD.SessionKey)`.
- **Estimated Complexity:** Low (1 hour)

---

## FE-010 — Missing TypeScript `strict` Mode, Explicit `any` Casts, `oxlint` Hook Warnings, Broken Favicon & Dead CSS/Assets

- **Issue ID:** `FE-010`
- **Title:** Missing TypeScript `strict` Mode, Explicit `any` Casts, `oxlint` Hook Warnings, Broken `/vite.svg` Favicon & Dead CSS/Assets
- **Category:** Frontend (`Type Safety, Linting & Asset Hygiene`)
- **Severity:** `LOW`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.React`
- **Exact File Path:** `TechStore.React/tsconfig.app.json`, `TechStore.React/index.html`, `TechStore.React/src/index.css`, `TechStore.React/src/types/index.ts`
- **Line Numbers:** `tsconfig.app.json:2–24`; `index.html:5`; `src/index.css:58–71`; `src/types/index.ts:18, 128–131`
- **Description:**
  1. `tsconfig.app.json` and `tsconfig.node.json` omit `"strict": true`.
  2. Ten explicit `: any` casts appear across `sellerService.ts:8`, `CartContext.tsx:59`, `AccountPage.tsx:57`, `CheckoutPage.tsx:61`, `LoginPage.tsx:25, 41`, `ProductDetailsPage.tsx:58`, `RegisterPage.tsx:47`, and `SellerCenterPage.tsx:36, 53`; `SellerProfile.status` (`types/index.ts:18`) uses `'Pending' | 'Approved' | 'Rejected' | string`, widening to `string`.
  3. `npm run lint` (`oxlint`) reports 7 warnings (`set-state-in-effect` and `only-export-components` breaking Vite Fast Refresh and React Compiler optimizations).
  4. `index.html:5` references `href="/vite.svg"`, which does not exist in `public/` (`public/favicon.svg` and `public/icons.svg` are unused; `src/assets/hero.png` and CSS classes `.cart-drawer` / `.page-enter*` in `index.css:58–71` are dead).
- **Steps to Reproduce:** Run `npm run lint` in `TechStore.React` (7 warnings) and inspect `index.html:5` vs `TechStore.React/public/`.
- **Expected Behavior:** `"strict": true` enabled, typed `AxiosError` helpers replacing `any`, `0` lint warnings, valid `/favicon.svg` link in `index.html`, and dead assets removed.
- **Actual Behavior:** Weakened type safety, 7 `oxlint` warnings, and broken `/vite.svg` reference.
- **Evidence:** `PROJECT_AUDIT/evidence/test-outputs/raw-build-test-audit-output.md` Section 3.
- **Business Impact:** Higher risk of subtle runtime type errors (such as `FE-001` and `FE-003`) and degraded developer experience.
- **Recommended Solution:** Enable `"strict": true`, introduce a typed `getApiErrorMessage(err: unknown): string` utility, move `useAuth`/`useCart` hooks or suppress Fast Refresh warnings cleanly, point `index.html:5` to `/favicon.svg`, and remove unused CSS/assets.
- **Estimated Complexity:** Low (2 hours)

---

## UX-004 — Brand Split (`TechShop` vs `TechStore`), Hardcoded Page `<title>`, Nested Double Cart Badge & Unclosed Desktop User Dropdown

- **Issue ID:** `UX-004`
- **Title:** Brand Split (`TechShop` vs `TechStore`), Hardcoded Page `<title>`, Nested Double Cart Badge & Unclosed Desktop User Dropdown
- **Category:** UI/UX (`Brand Consistency & Interaction Polish`)
- **Severity:** `LOW`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore` MVC Shared Views & `TechStore.React` (`Navbar.tsx`)
- **Exact File Path:** `TechStore/Views/Shared/_Customer.cshtml`, `TechStore/Views/Shared/Components/ShoppingCart/Default.cshtml`, `TechStore.React/src/components/Navbar.tsx`
- **Line Numbers:** `_Customer.cshtml:12, 168–170`; `Default.cshtml:3`; `Navbar.tsx:19, 151–201`
- **Description:**
  1. MVC layouts (`_Customer.cshtml`, `_Dashboard.cshtml`, `_Layout.cshtml`) brand the platform as **TechShop** (and `appsettings.json` uses `admin@techshop.com`), whereas Identity pages, emails, and `TechStore.React` brand it as **TechStore**.
  2. `_Customer.cshtml:12` hardcodes `<title>TechShop | Best Tech Offers</title>`, ignoring `@ViewData["Title"]` across all Customer pages (hurting browser tab usability and SEO).
  3. `_Customer.cshtml:168–170` and `_Layout.cshtml:142–144` wrap `@await Component.InvokeAsync("ShoppingCart")` inside `<span class="badge bg-primary ...">`, while `Default.cshtml:3` renders another `<span class="badge bg-dark ...">@Model</span>` inside it (nested double pill badge).
  4. In `TechStore.React/src/components/Navbar.tsx:151–201`, opening the desktop user account dropdown (`userMenuOpen`) attaches no outside-click or `Escape` listener, leaving the menu floating over page content until toggled again.
- **Steps to Reproduce:** Inspect `_Customer.cshtml:12, 168–170`, `Default.cshtml:3`, and `Navbar.tsx:151–201`.
- **Expected Behavior:** Unified **TechStore** brand identity, dynamic `@ViewData["Title"] - TechStore` document titles, single badge wrapper, and outside-click/`Escape` dismissal on dropdown menus.
- **Actual Behavior:** Mixed brand names, static page titles, nested double cart badges, and sticky dropdown menus.
- **Evidence:** Direct view/component source inspection.
- **Business Impact:** Diminished brand trust, poor browser-tab navigation, and minor UI friction.
- **Recommended Solution:** Standardize brand naming to `TechStore`, render `@(ViewData["Title"] != null ? $"{ViewData["Title"]} | TechStore" : "TechStore")` in `_Customer.cshtml`, remove the redundant inner `<span class="badge">` in `Default.cshtml`, and add a click-outside/Escape listener (or Headless UI `<Menu>`) in `Navbar.tsx`.
- **Estimated Complexity:** Low (1–2 hours)

---

## QA-003 — `FluentAssertions` v8 Commercial Licensing Warning, Deprecated Test/Paging Packages & Shallow Status-Only Assertions

- **Issue ID:** `QA-003`
- **Title:** `FluentAssertions` v8 Commercial Licensing Warning, Deprecated Test/Paging Packages & Shallow Status-Only Assertions
- **Category:** QA & Automated Testing (`Tooling, Licensing & Assertion Quality`)
- **Severity:** `LOW`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** `TechStore.Tests` & `TechStore.Services`
- **Exact File Path:** `TechStore.Tests/TechStore.Tests.csproj`, `TechStore.Services/TechStore.Services.csproj`, `TechStore.Tests/Controllers/CategoriesControllerTests.cs`
- **Line Numbers:** `TechStore.Tests.csproj:15, 20`; `TechStore.Services.csproj:12`; `CategoriesControllerTests.cs:38–56`
- **Description:**
  1. `TechStore.Tests.csproj:15` uses `FluentAssertions` `8.4.0`, which prints an Xceed commercial license warning on every `dotnet test` run (free only for non-commercial use; commercial deployments require paid Xceed subscriptions).
  2. `dotnet list package --deprecated` flags `X.PagedList.Mvc.Core` `9.1.2` (`TechStore.Services.csproj:12`) and `xunit` `2.9.2` (`TechStore.Tests.csproj:20`) as legacy/deprecated.
  3. `CategoriesControllerTests.cs:38–56` asserts only `okResult.StatusCode.Should().Be(200)` without inspecting `okResult.Value`, which contributed to the `/api/categories` envelope mismatch (`FE-001`) going undetected.
- **Steps to Reproduce:** Run `dotnet test TechStore.sln` and `dotnet list TechStore.sln package --deprecated`.
- **Expected Behavior:** MIT/Apache-licensed assertion library (e.g., `FluentAssertions` pinned to `7.x` MIT, `Shouldly`, or native `xUnit` `Assert`) if commercial use is planned, non-deprecated paging packages, and payload-level assertions on controller unit tests.
- **Actual Behavior:** Commercial license banner on every test run, deprecated packages, and status-code-only assertions.
- **Evidence:** `PROJECT_AUDIT/evidence/test-outputs/raw-build-test-audit-output.md` Sections 2 & 4.
- **Business Impact:** Legal/licensing compliance risk for commercial use of `FluentAssertions 8.x` and weak API contract regression detection.
- **Recommended Solution:** Migrate to `Shouldly` or `FluentAssertions 7.2.0` (MIT) unless an Xceed license is held, migrate `X.PagedList.Mvc.Core` to `X.Web.PagedList`, and assert strongly typed response DTO bodies in all controller tests.
- **Estimated Complexity:** Low (2 hours)

---

## DEVOPS-003 — Orphaned 0-Byte Root `Areas/` Files, Stale `/weatherforecast/` HTTP File, Missing Structured Logging & Incomplete GDPR Annotations

- **Issue ID:** `DEVOPS-003`
- **Title:** Orphaned 0-Byte Root `Areas/` Files, Stale `/weatherforecast/` HTTP File, Missing Structured Logging & Incomplete GDPR Annotations
- **Category:** DevOps & Compliance (`Repository Hygiene & Observability`)
- **Severity:** `LOW`
- **Confidence Level:** Confirmed (100%)
- **Affected Component:** Repository Root, `TechStore.Api`, `TechStore.Entities`
- **Exact File Path:** `Areas/` (solution root), `TechStore.Api/TechStore.Api.http`, `TechStore.Entities/Models/ApplicationUser.cs`
- **Line Numbers:** `TechStore.Api.http:3`; `ApplicationUser.cs:11–30`
- **Description:**
  1. Five orphaned `0`-byte `.cshtml` files exist under `d:\Projects\MVC\TechStore\Areas\` outside the `TechStore\` project directory, alongside orphaned `TechStore\Views\Home\Index.cshtml` and `Privacy.cshtml`.
  2. `TechStore.Api/TechStore.Api.http:3` still points to the template `/weatherforecast/` route instead of real TechStore API endpoints.
  3. Neither `TechStore` nor `TechStore.Api` configures structured logging (e.g., Serilog / JSON console formatter / OpenTelemetry) or `stdout` log rotation, and `DbInitializer` writes errors via `Console.WriteLine`.
  4. `ApplicationUser` (`lines 11–30`) omits `[PersonalData]` on custom PII properties (`Name`, `Address`, `City`), causing Identity's `DownloadPersonalData` export (`DownloadPersonalData.cshtml.cs:49–54`) to omit customer address/name data.
- **Steps to Reproduce:** List files under `d:\Projects\MVC\TechStore\Areas\`, read `TechStore.Api/TechStore.Api.http`, and inspect `ApplicationUser.cs:11–30`.
- **Expected Behavior:** Clean repository tree without empty scaffold leftovers, working `.http` API collection, structured `ILogger` usage everywhere, and `[PersonalData]` on all user PII properties.
- **Actual Behavior:** Orphaned 0-byte directories, broken `.http` file, `Console.WriteLine` in `DbInitializer`, and incomplete personal-data export.
- **Evidence:** Repository file manifest and `ApplicationUser.cs:11–30`.
- **Business Impact:** Developer confusion during navigation/onboarding, degraded production troubleshooting, and incomplete GDPR data portability exports.
- **Recommended Solution:** Remove the orphaned root `Areas/` directory, update `TechStore.Api.http` with valid API endpoints, inject `ILogger<DbInitializer>`, and add `[PersonalData]` to `ApplicationUser.Name`, `Address`, and `City`.
- **Estimated Complexity:** Low (1 hour)
