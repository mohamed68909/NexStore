# End-to-End (E2E) & Live Browser UI Inspection Results

**Execution Date:** 2026-11-17

---

## 1. Repository E2E Test Suites (Playwright / Cypress / Selenium)
- **Status:** **NOT CONFIGURED (`0` automated E2E scripts in repository)** (`QA-002`)

---

## 2. Live Browser Inspection Executed (`TechStore.React` on `http://localhost:5173`)
Using Vite `v8.3.1` (`npx vite --port 5173 --strictPort`) and the built-in automated webview browser (host-verified origin `http://localhost:5173`), live visual, responsive, console, and keyboard E2E checks were executed across desktop (`1280x800`) and mobile (`375x812`) viewports:

| Workflow / Route Tested | Viewport | Outcome | Verified Findings |
| :--- | :---: | :---: | :--- |
| Home Storefront (`/`) | `1280x800` | **FAIL** | Uncaught `AxiosError` promise rejection in console (`HomePage.tsx`); blank white void under "Featured Products" with no error/retry UI (`FE-007`); default Vite `/vite.svg` reference (`FE-010`). |
| Cart Drawer (`/` global) | `1280x800` | **FAIL** | Closed drawer (`x: 1316.8`) remains in keyboard `Tab` order, trapping focus off-screen (`x: 1628.8`, `x: 1429.4`); pressing `Escape` when open does not close drawer; close `×` button has no `aria-label` (`A11Y-001`). |
| Product Catalog (`/products`) | `1280x800` | **FAIL** | Uncaught `AxiosError` in console; silent blank white void in product grid (`FE-007`); Sort `<select>` lacks `<label>` / `aria-label` (`A11Y-001`). |
| Product Catalog Filters (`/products`) | `375x812` | **FAIL** | Clicking `"Filters"` opens `w-60` (`240px`) sidebar horizontally inside `flex gap-8`, crushing product grid column to `56px` wide (`UX-002`). |
| Login Form (`/login`) | `1280x800` | **FAIL** | Clicking `<label>` (`Email`, `Password`) fails to focus input (`focusedInputAfterClick: null`); password eye button has no `aria-label` (`A11Y-001`). |
| Register Form (`/register`) | `1280x800` & `375x812` | **FAIL** | All 7 `<label>`s disconnected from inputs (`A11Y-001`); `City`/`Address` 2-col grid squeezed to `125px` on `375px` mobile; mobile navbar search placeholder truncated to `"Search produc"` (`UX-002`). |
| Not Found Route (`/does-not-exist`) | `1280x800` | **FAIL** | `"404"` display text (`text-gray-100` on `bg-gray-50`, `1.08:1`) nearly invisible (`A11Y-002`); page lacks `<h1>` (`A11Y-003`); `"Go Home"` uses full-reload `<a href="/">` (`UX-003`). |

**Host-Verified Visual Evidence:** [`evidence/screenshots/react-mobile-register-and-navbar.png`](../evidence/screenshots/react-mobile-register-and-navbar.png)

---

## 3. Workflows Not Executed Live (Blocked by Database Safety Rule #4 & External Sandbox Keys)
- **MVC Razor Pages & Admin Dashboard Live Rendering:** Not booted live because `TechStore/Program.cs:132` runs `MigrateAsync()` on startup against `(localdb)\MSSQLLocalDB` (`IsFullTextInstalled = 0`, 9 pending migrations), which would mutate and corrupt the user's database (`DB-001`). Audited via 100% static template/CSS/controller inspection.
- **Authenticated API Mutations, Stripe Live Sandbox Checkout & SMTP Email Delivery:** `appsettings.json` contains placeholder Stripe (`YOUR_STRIPE_*`) and Gmail SMTP (`YOUR_SMTP_HOST`) settings, and `TechStore.Api` could not be booted without triggering `MigrateAsync()`. Audited via complete code-path tracing across `CartService`, `OrderService`, `OTPService`, and `EmailSender`.
