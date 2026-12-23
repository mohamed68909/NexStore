# UI/UX Design & User Experience Audit Report (`UI_UX_REPORT.md`)

**Audit Date:** 2026-11-17  
**UI/UX Scorecard Rating:** **56 / 100**  
**Verification Method:** Full static template/CSS audit across MVC & React **+** Host-verified live browser inspection of `TechStore.React` (`http://localhost:5173`) at Desktop (`1280x800`) and Mobile (`375x812`) viewports.  
*(Note: MVC Razor pages could not be rendered live without triggering `MigrateAsync()` on `(localdb)\MSSQLLocalDB` where `IsFullTextInstalled = 0`; MVC findings are derived from exact Razor/CSS source inspection.)*

---

## 1. Live Browser Visual & Responsive Findings (`TechStore.React`)

1. **Mobile Filter Sidebar Crushes Product Grid to `56px` (`UX-002` — MEDIUM, Live-Verified at `375x812`):**
   - On `/products`, `<div className="flex gap-8">` keeps `flex-row` on mobile. Clicking `"Filters"` reveals `<aside className="shrink-0 w-60 space-y-6 block">` (`240px`), leaving only **`56px`** (`x: 288, width: 56`) for the main content column!
2. **Mobile Navbar Truncation & Form Squeeze (`UX-002` — Live-Verified Screenshot):**
   - At `375x812`, the navbar search input placeholder truncates mid-word to `"Search produc"`, and `City` / `Address` (`grid-cols-2` without `sm:` breakpoint) squeeze to `125.2px` each on `/register` and `/account`.
   - **Visual Evidence:** [`evidence/screenshots/react-mobile-register-and-navbar.png`](./evidence/screenshots/react-mobile-register-and-navbar.png)
3. **Silent Blank White Voids on API Failure (`FE-007` — Live-Verified at `1280x800`):**
   - When `/api/products` or `/api/categories` fails, both `/` ("Featured Products") and `/products` render an empty white void with zero error banner, illustration, or **"Retry"** button.
4. **Nearly Invisible `404` Display Text (`A11Y-002` — Live-Verified at `1280x800`):**
   - `/does-not-exist` renders `"404"` in `text-gray-100` (`#f3f4f6`) on `bg-gray-50` (`#f9fafb`) — a **`1.08:1`** contrast ratio that makes the graphic practically invisible.
5. **Jarring Cart Drawer Skeleton Flash (`PERF-002`):**
   - Every `+` or `-` click in `CartDrawer` triggers `setIsLoading(true)`, replacing all cart items with pulsing gray skeleton blocks, resetting scroll position, and losing button focus.
6. **Misleading Stock & Wishlist Affordances (`UX-003`):**
   - Out-of-stock products on `ProductDetailsPage.tsx:163` display `"Out of stock"` inside a **green** success pill (`text-green-600 bg-green-50`), while the disabled `"Add to Cart"` button retains active blue styling without `disabled:opacity-50`.
   - Clicking `"Add to Cart"` while logged out shows an error toast **and** turns the button green (`"✓ Added to Cart!"`, `FE-006`).
   - Wishlist hearts on `ProductCard` never fill to indicate saved status and cannot toggle off; `ProductDetailsPage` has no Wishlist button at all.
7. **Navigation Gaps & Full-Page Reloads (`UX-003`, `UX-004`):**
   - Neither desktop nor mobile `Navbar` includes a `"Products"` / `"Shop"` link.
   - Desktop user dropdown (`Navbar.tsx:151-201`) stays open when clicking outside or pressing `Escape`.
   - Footer links (`"New Arrivals"` -> `/products?q=`, `"Best Sellers"` -> `/products`) do not filter/sort as labeled and use raw `<a href>` causing full browser reloads.

---

## 2. MVC Storefront, Identity & Admin Dashboard UX Findings

1. **Bootstrap 4 vs Bootstrap 5 Collision in Admin (`UX-001` — HIGH):**
   - `_Dashboard.cshtml` pairs AdminLTE 3.2 (**Bootstrap 4.6.1 CSS**, omitting `site.css`) with **Bootstrap 5.3.2 JS** and BS5 classes (`form-select`, `me-*`, `ms-*`, `fw-bold`, `gap-*`) across all 16 Admin views, breaking `<select>` styling, spacing utilities, and BS4 `data-toggle="dropdown"` menus, while `_Toaster.cshtml` reloads jQuery a second time and clobbers jQuery UI.
2. **Global RTL Override Inside LTR English Layout (`UX-003` — MEDIUM):**
   - `wwwroot/css/site.css:309-311` forces `.text-start { text-align: right !important; }` and places `.password-toggle-icon` at `left: 15px` (`line 536`) despite `<html lang="en" dir="ltr">`, right-aligning LTR form labels/tables and colliding with typed password characters.
3. **Dead Buttons, Missing Admin Logout & Silent Errors (`BE-004`, `FE-009`, `UX-003`):**
   - **Broken Fulfillment CTA (`BE-004`):** `"Start Processing"` on `Admin/Order/Details.cshtml:149` (`StartProccess`) 404s.
   - **No Admin Logout:** `_Dashboard.cshtml` provides no Logout control anywhere in the navbar or sidebar.
   - **Dead Controls:** `All` / `In Progress` / `Delivered` filter buttons (`Admin/Order/Index.cshtml:15-19`), fake `"15"` notification bell (`_Dashboard.cshtml:192`), social login `href="#"` buttons (`Login.cshtml:82-84`), and footer/hero `href="#"` links (`_Customer.cshtml`) do nothing when clicked.
   - **Dropped Feedback (`FE-009`):** Customer checkout/cart errors stored in `TempData["error"]` / `TempData["Error"]` are never rendered anywhere in `_Customer.cshtml`, and `OrderConfirmation.cshtml` thanks the customer even when payment failed!
4. **Viewport Clipping & Brand Fragmentation (`UX-002`, `UX-004`):**
   - `VerifyOTP.cshtml`, `ForgotPassword.cshtml`, and `ResetPassword.cshtml` set `height: 100vh; overflow: hidden;`, clipping cards on landscape phones or 200% zoom.
   - Brand name alternates between **TechShop** (`_Customer.cshtml`, `_Dashboard.cshtml`, `_Layout.cshtml`) and **TechStore** (Identity & React), and navigating to `/Identity/Account/Manage` abruptly swaps the user between two completely different visual themes (`_Customer.cshtml` vs `_Layout.cshtml`).
