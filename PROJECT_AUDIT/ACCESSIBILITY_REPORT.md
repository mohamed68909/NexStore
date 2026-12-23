# Accessibility Audit Report (`ACCESSIBILITY_REPORT.md`)

**Audit Date:** 2026-11-17  
**Accessibility Scorecard Rating:** **44 / 100**  
**Standard Evaluated:** Web Content Accessibility Guidelines (**WCAG 2.1 Level A & Level AA**)  
**Methodology:** Exhaustive JSX/Razor/CSS source audit + Live browser accessibility-tree, keyboard `Tab`/`Escape`, and label-click verification on `http://localhost:5173`.

---

## 1. WCAG 2.1 Conformance Summary

| WCAG Criterion | Level | Status | Key Violations Found |
| :--- | :---: | :---: | :--- |
| **1.1.1 Non-text Content** | A | **FAIL** | Missing `alt` attributes on product/confirmation `<img>` tags in MVC `Cart/Index`, `OrderConfirmation`, `Order/Details`, and `Admin/Product/Create` & `Edit` (`A11Y-003`). |
| **1.3.1 Info & Relationships** | A | **FAIL** | 21+ `<label>`s missing `htmlFor`/`id` in React (`LoginPage`, `RegisterPage`, `AccountPage`, `CheckoutPage`) and 14+ in MVC (`Cart/Summary`, `Admin/Order/Details`); nested `<main>` landmarks in React; 10+ pages missing `<h1>` (`A11Y-001`, `A11Y-003`). |
| **1.4.3 Contrast (Minimum)** | AA | **FAIL** | `1.08:1` React `404` display text; `1.06:1` MVC `MyOrders` icon; `2.54:1` `text-gray-400` review metadata & `#10b981` Admin KPI card; `2.81:1` `#f97316` KPI card; `3.81:1` footer/sidebar `.text-muted` (`A11Y-002`). |
| **1.4.10 Reflow** | AA | **FAIL** | Mobile `/products` filter crushes content to `56px` wide; MVC `VerifyOTP`/`ForgotPassword`/`ResetPassword` set `height: 100vh; overflow: hidden` clipping zoomed content (`UX-002`). |
| **2.1.1 Keyboard** | A | **FAIL** | MVC password toggles (`<i class="toggle-password">`) and Admin product delete (`<a onClick=...>`) are non-focusable via keyboard; React `CartDrawer` ignores `Escape` (`A11Y-001`). |
| **2.4.1 Bypass Blocks** | A | **FAIL** | Zero `"Skip to main content"` links in `RootLayout.tsx`, `_Customer.cshtml`, `_Dashboard.cshtml`, or `_Layout.cshtml` (`A11Y-003`). |
| **2.4.3 Focus Order** | A | **FAIL** | Closed off-screen `CartDrawer` (`translate-x-full`) lacks `inert`/`hidden`, capturing keyboard `Tab` focus into invisible off-screen elements (`x: 1628.8`, `x: 1429.4`) on every page (`A11Y-001`). |
| **2.4.7 Focus Visible** | AA | **FAIL** | `Cart/Summary.cshtml:40-43` (`box-shadow: none`), `summary.css:89-92` (`outline: none`), `site.css:451`, and 20+ `.shadow-none` inputs strip visible keyboard focus rings (`A11Y-002`). |
| **3.3.2 Labels or Instructions** | A | **FAIL** | Search (`Navbar.tsx`), Sort (`ProductsPage.tsx`), OTP inputs (`LoginPage`, `RegisterPage`, `VerifyOTP`), Review inputs (`ProductDetailsPage`), and MVC Quantity input have zero `<label>` or `aria-label` (`A11Y-001`). |
| **4.1.2 Name, Role, Value** | A | **FAIL** | `CartDrawer` lacks `role="dialog"` / `aria-modal="true"`; icon-only buttons (`×` close, password eye, cart `+/-`/trash, pagination chevrons, mobile togglers) lack `aria-label` and `aria-expanded` (`A11Y-001`). |

---

## 2. Priority Accessibility Remediation Checklist

1. **Fix `CartDrawer` Modal Semantics & Off-Screen Focus (`A11Y-001` — Immediate):**
   - Replace custom `<div className="translate-x-full">` in `TechStore.React/src/components/CartDrawer.tsx` with `<Dialog>` + `<DialogPanel>` from `@headlessui/react` (already installed in `package.json`!), which automatically provides `role="dialog"`, `aria-modal="true"`, focus trapping, `Escape` key closing, focus restoration, and unmounting/`inert` when closed.
2. **Connect All Form `<label>`s & Name All Inputs (`A11Y-001`):**
   - Add matching `htmlFor` / `id` (using React 19 `useId()` or `asp-for` in Razor) to every input across `LoginPage`, `RegisterPage`, `AccountPage`, `CheckoutPage`, `Cart/Summary.cshtml`, and `Admin/Order/Details.cshtml`.
   - Add explicit `aria-label`s to Navbar Search, Products Sort `<select>`, OTP inputs (`inputMode="numeric"` + `autoComplete="one-time-code"`), and Review inputs.
3. **Make All Interactive Icon Controls Keyboard-Accessible & Named (`A11Y-001`):**
   - Convert `<i class="toggle-password">` (`Login.cshtml`, `Register.cshtml`) and `<a onClick=DeleteItem(...)>` (`products.js`) into `<button type="button" aria-label="...">`.
   - Add `aria-label`s to all icon-only buttons (`Close cart`, `Show password`, `Increase quantity`, `Decrease quantity`, `Remove <Product Name>`) and `aria-expanded` on menu togglers.
4. **Restore Focus Rings & Fix Color Contrast (`A11Y-002`):**
   - Remove `outline: none` / `box-shadow: none` / `.shadow-none` overrides and apply `focus-visible:ring-2 focus-visible:ring-blue-600` (React) and standard `:focus-visible` outlines (MVC).
   - Upgrade low-contrast text tokens (`text-gray-400` -> `text-gray-600`, `404` `text-gray-100` -> `text-gray-400`/`700`, Admin `#10b981`/`#f97316` white text -> dark `#064e3b`/`#7c2d12` or darker badge fills).
5. **Fix Landmarks, Headings & `alt` Text (`A11Y-003`):**
   - Replace inner `<main>` with `<section>`/`<div>` in `SellerCenterPage.tsx` and `WishlistPage.tsx`, add Skip-to-Content links, ensure every route has one `<h1>`, and add `alt="@item.Product.Name"` to all MVC product images (`alt=""` on decorative illustrations).
