# Frontend Static Analysis, Type Checking & Component Test Results (`TechStore.React`)

**Execution Date:** 2026-11-17  
**Project Directory:** `d:\Projects\MVC\TechStore\TechStore.React`

---

## 1. Automated Component / Unit Tests
- **Status:** **NOT PRESENT (`0` tests)** (`QA-002`)
- **Findings:** Neither `vitest`, `jest`, `@testing-library/react`, nor any `*.test.ts(x)` / `*.spec.ts(x)` files exist in `TechStore.React`. Consequently, no automated frontend unit or component tests could be executed, and **none are marked passed**.

---

## 2. Linting (`npm run lint` -> `oxlint` v1.81.0)
- **Status:** **PASSED WITH WARNINGS** (`Exit Code 0`, `0 errors`, `7 warnings` in `128ms` across `31 files`, `116 rules`)
- **Warnings Recorded (`FE-010`):**
  1. `src/context/AuthContext.tsx:72:17` — `react(only-export-components)`: Exporting `useAuth` alongside `AuthProvider` disables Vite Fast Refresh.
  2. `src/context/CartContext.tsx:114:17` — `react(only-export-components)`: Exporting `useCart` alongside `CartProvider` disables Vite Fast Refresh.
  3. `src/pages/Products/ProductsPage.tsx:49:5` — `react(set-state-in-effect)`: `loadProducts()` sets state synchronously inside `useEffect`.
  4. `src/context/CartContext.tsx:50:21` — `react(set-state-in-effect)`: `fetchCart()` sets `setIsLoading(true)` synchronously inside `useEffect`.
  5. `src/components/Navbar.tsx:25:7` — `react(set-state-in-effect)`: `setSearchResults([])` called synchronously inside `useEffect`.
  6. `src/pages/ProductDetails/ProductDetailsPage.tsx:33:5` — `react(set-state-in-effect)`: `setIsLoading(true)` called synchronously inside `useEffect`.
  7. `src/pages/ProductDetails/ProductDetailsPage.tsx:45:10` — `react(set-state-in-effect)`: `setReviewEligibility(null)` called synchronously inside `useEffect`.

---

## 3. TypeScript Type Checking (`npx tsc -b --noEmit`)
- **Status:** **PASSED** (`Exit Code 0`, `0 compiler errors`, TypeScript `~6.0.2`)
- **Limitations Noted (`FE-010`):** `"strict": true` is not enabled in `tsconfig.app.json`, and 10 explicit `: any` casts + untyped `api.get<Category[]>('/categories')` assertions hid runtime contract crashes (`FE-001`, `FE-003`).
