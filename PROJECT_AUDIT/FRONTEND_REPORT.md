# Frontend Engineering Audit Report (`FRONTEND_REPORT.md`)

**Audit Date:** 2026-11-17  
**Frontend Scorecard Rating:** **45 / 100**  
**Applications Covered:** `TechStore.React` (React 19.2 + TypeScript 6.0 + Vite 8.3 + Tailwind CSS 4.3 SPA) & `TechStore` MVC Client Assets (Razor + Bootstrap + jQuery + DataTables)

---

## 1. Architecture & Build Overview (`TechStore.React`)

- **Structure:** Clean modular organization (`src/components`, `src/context`, `src/layouts`, `src/pages`, `src/services`, `src/types`) using React Router v7, Axios, Lucide icons, and `react-hot-toast`.
- **Compilation & Static Analysis:** `tsc -b --noEmit` and `vite build` succeed with `0` errors; `oxlint` reports `7` warnings (`set-state-in-effect` and `only-export-components` disabling Fast Refresh in `AuthContext.tsx` and `CartContext.tsx`, `FE-010`).
- **Critical Architecture Gaps:** No React `ErrorBoundary` exists anywhere in the component tree (so any render exception white-screens the entire SPA), zero `React.lazy()` code splitting is used (`418.03 kB` single JS chunk, `PERF-002`), `import.meta.env` is never used (hardcoding `/api` and `http://localhost:5292`), and zero automated tests exist (`QA-002`).

---

## 2. Critical & High Frontend / API Integration Defects

| ID | Severity | Location | Technical Failure |
| :--- | :---: | :--- | :--- |
| `FE-001` | **CRITICAL** | `categoryService.ts:5`, `ProductsPage.tsx:64,137`, `SellerCenterPage.tsx:92`, `HomePage.tsx:97` | `/api/categories` returns `{ success: true, data: [...] }`, not `Category[]`. Calling `categories.find()` / `categories.map()` throws uncaught `TypeError` and white-screens `/products` and `/seller`, while hiding categories on `/`. |
| `FE-002` | **CRITICAL** | `ProductCard.tsx:14`, `CartDrawer.tsx:6`, `Navbar.tsx:111`, `CheckoutPage.tsx:9`, `ProductDetailsPage.tsx:11`, `SellerCenterPage.tsx:101` | Hardcoded `http://localhost:5292` baked into production JS bundle + `TechStore.Api` writes seller images to unserved `TechStore.Api/Images/Products/` without `UseStaticFiles()` or Vite `/Images` proxy. |
| `FE-003` | **HIGH** | `CartContext.tsx:60`, `CheckoutPage.tsx:62`, `LoginPage.tsx:26` | Passing ASP.NET `ProblemDetails` / `ValidationProblemDetails` JSON objects to `toast.error()` crashes React (`Objects are not valid as a React child`); conversely, `CheckoutPage` reads `.data?.message` and drops plain-string stock/checkout errors, and `429` rate limits show wrong-password messages. |
| `FE-004` | **HIGH** | `RegisterPage.tsx:25`, `LoginPage.tsx:17-31` | Email OTP verification only exists in ephemeral `RegisterPage` state. Reloading or leaving `/register` before OTP entry permanently locks the user out (`Login` returns `401` string with no OTP UI; `Register` returns `400 Email is taken`). |
| `FE-005` | **HIGH** | `AuthContext.tsx:23-56`, `api.ts:18-29` | 7-day JWT stored twice in `localStorage`; `refreshUser()` forgets to update `techstore_token`; global `401` interceptor wipes active login sessions whenever `OrdersController.GetOrderDetails` returns `401` for another user's order ID. |
| `FE-006` | **HIGH** | `OrdersPage.tsx:23-41`, `CheckoutPage.tsx:25-38`, `ProductDetailsPage.tsx:65-70`, `AccountPage.tsx:13-36` | Post-Stripe redirect race leaves purchased items in Navbar cart; `<StrictMode>` double-fires `cancelCheckout` triggering spurious `409` error toasts; `handleAddToCart` turns green (`"✓ Added to Cart!"`) even when `addToCart` fails; blank `phoneNumber: ""` fails `[Phone]` validation (`400`) on `AccountPage`. |

---

## 3. State Management, Routing & Feature Completeness (`FE-007`–`FE-010`)

- **Async Race Conditions & Blank Failure States (`FE-007`):** Live browser testing on `http://localhost:5173/` and `/products` verified unhandled `AxiosError` promise rejections in console and silent blank white voids when catalog endpoints fail. Zero `AbortController` cancellation is used across all 9 services, and `ProductDetailsPage` fails to reset `notFound` and `count` when `:id` changes via Navbar search navigation.
- **Incomplete Workflows & RBAC (`FE-008`, `BE-003`):**
  - Zero coupon UI or API integration in React (`BE-003`).
  - `ProtectedRoute.tsx` lacks `allowedRoles` (`UserDto` omits `roles`) and drops `location` return-URL state on login redirect.
  - `ProductsPage` Sort dropdown does nothing when viewing a category or search query.
  - `SellerCenterPage` lacks product edit (`PUT /api/sellers/products/{id}`) and labels rejected listings `"Pending review"`.
  - `OrdersPage` renders `"Rejected"` orders with a yellow `"Pending"` badge; `CheckoutPage` ignores saved user address/city/phone.
- **MVC Client-Side Defects (`FE-009`, `UX-001`):**
  - `_Customer.cshtml` omits `jquery.min.js`, causing `Uncaught ReferenceError: jQuery is not defined` on `/Customer/Cart/Summary`.
  - `_Customer.cshtml` omits `_Toaster` (and `_Toaster.cshtml` ignores `error`/`Error`/`success` keys), silently swallowing checkout/cart error notifications.
  - `_Dashboard.cshtml` mixes Bootstrap 4.6 CSS with Bootstrap 5.3 JS/classes and loads jQuery + Toastr twice (`UX-001`).
  - TinyMCE 6 initialization in `Admin/Category/Create.cshtml:66` requests the removed `textcolor` plugin (404 console error), and `Admin/Product/Create.cshtml:86` requests missing `~/img/upload-placeholder.png` (404).
