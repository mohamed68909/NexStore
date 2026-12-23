# Integration & API Contract Test Results

**Execution Date:** 2026-11-17

---

## 1. Existing EF Core Integration Tests (`ApplicationDbContextTests`)
- **Executed:** `4` tests via `dotnet test TechStore.sln` (`Passed: 4`, `Failed: 0`)
  - `CanAddAndRetrieveCategory` (`4ms`)
  - `ShoppingCart_CanStoreAndQueryItemsByUser` (`19ms`)
  - `CanAddProductWithCategoryRelationship` (`55ms`)
  - `OrderHeader_WithOrderDetails_CanBePersisted` (`2s`)
- **Critical Audit Limitation (`QA-002`):** These 4 tests configure `UseInMemoryDatabase` (`ApplicationDbContextTests.cs:17`), which does **not** execute SQL Server DDL, foreign-key constraints, unique indexes, transactions, `ExecuteUpdateAsync`, or Full-Text Search (`FREETEXTTABLE`).

---

## 2. HTTP Pipeline Integration Tests (`Microsoft.AspNetCore.Mvc.Testing`)
- **Status:** **NOT IMPLEMENTED (`0` tests)**
- Although `TechStore.Tests.csproj:16` references `Microsoft.AspNetCore.Mvc.Testing` (`9.0.0`), zero `WebApplicationFactory<Program>` tests exist in the repository.

---

## 3. Live API Runtime Execution Constraint (Documented Safely)
- **Why Live SQL Server Boot Was Blocked:**
  1. Both `TechStore/Program.cs:132` and `TechStore.Api/Program.cs:179` unconditionally run `await SeedDb()` -> `await _context.Database.MigrateAsync()` before `app.Run()`.
  2. Read-only `dotnet ef migrations list` confirmed **9 pending migrations** (`20261006...`–`20261007...`) on the configured `Server=(localdb)\MSSQLLocalDB;Database=TechStore` instance.
  3. Read-only `sqlcmd` confirmed `(localdb)\MSSQLLocalDB` has **`IsFullTextInstalled = 0`** (`Express Edition 15.0.4382.1`), meaning booting either app would partially apply `20261006103334_AddProductSearchTextAndFullTextIndex` (`AddColumn("SearchText")`) and crash mid-migration on `CREATE FULLTEXT CATALOG`, violating Audit Rule #4 (*"Do not modify database schemas or migrations"*).
- **Evidence-Based Contract Verification Performed Instead:** Every single frontend service in `TechStore.React/src/services/*.ts` was cross-checked line-by-line against every `TechStore.Api/Controllers/*.cs` endpoint and `DTOs/*.cs` contract, uncovering `FE-001` (`/api/categories` envelope crash), `FE-002` (split image paths), `FE-003` (`ProblemDetails` object crash & swallowed checkout error strings), `FE-004` (unverified OTP login dead-end), `FE-005` (`401` ownership logout & `refreshUser` token desync), and `FE-006` (`[Phone]` `""` `400` validation rejection).
