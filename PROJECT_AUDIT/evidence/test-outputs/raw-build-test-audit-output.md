# Evidence Log — Automated Test, Lint, Build & Vulnerability Outputs

**Generated:** 2026-11-17  
**Workspace:** `d:\Projects\MVC\TechStore`

---

## 1. `.NET 9` Solution Build (`dotnet build TechStore.sln --nologo`)
- **Exit Code:** `0` (Succeeded with 2 NuGet vulnerability warnings)
- **Elapsed Time:** `00:00:04.79`

```text
  Determining projects to restore...
D:\Projects\MVC\TechStore\TechStore.Utilities\TechStore.Utilities.csproj : warning NU1902: Package 'MailKit' 4.10.0 has a known moderate severity vulnerability, https://github.com/advisories/GHSA-9j88-vvj5-vhgr [D:\Projects\MVC\TechStore\TechStore.sln]
  All projects are up-to-date for restore.
  TechStore.Entities -> D:\Projects\MVC\TechStore\TechStore.Entities\bin\Debug\net9.0\TechStore.Entities.dll
  TechStore.Utilities -> D:\Projects\MVC\TechStore\TechStore.Utilities\bin\Debug\net9.0\TechStore.Utilities.dll
  TechStore.DataAccess -> D:\Projects\MVC\TechStore\TechStore.DataAccess\bin\Debug\net9.0\TechStore.DataAccess.dll
  TechStore.Services -> D:\Projects\MVC\TechStore\TechStore.Services\bin\Debug\net9.0\TechStore.Services.dll
  TechStore.Api -> D:\Projects\MVC\TechStore\TechStore.Api\bin\Debug\net9.0\TechStore.Api.dll
  TechStore.Tests -> D:\Projects\MVC\TechStore\TechStore.Tests\bin\Debug\net9.0\TechStore.Tests.dll
  TechStore -> D:\Projects\MVC\TechStore\TechStore\bin\Debug\net9.0\TechStore.dll

Build succeeded.
    2 Warning(s)
    0 Error(s)
Time Elapsed 00:00:04.79
```

---

## 2. `.NET 9` Test Suite Execution (`dotnet test TechStore.sln --no-build --verbosity normal`)
- **Exit Code:** `1` (**FAILED**)
- **Total Tests:** `35` | **Passed:** `34` | **Failed:** `1`
- **Duration:** `6.2832 Seconds`

```text
[xUnit.net 00:00:02.89]     TechStore.Tests.Services.CartServiceTests.IncrementItem_WhenValid_IncreasesCountAndReturnsNewCount [FAIL]
[xUnit.net 00:00:02.89]       Expected result to be 4, but found 0 (difference of -4).
[xUnit.net 00:00:02.89]       Stack Trace:
[xUnit.net 00:00:02.89]         D:\Projects\MVC\TechStore\TechStore.Tests\Services\CartServiceTests.cs(154,0): at TechStore.Tests.Services.CartServiceTests.IncrementItem_WhenValid_IncreasesCountAndReturnsNewCount()

Test Run Failed.
Total tests: 35
     Passed: 34
     Failed: 1
 Total time: 6.2832 Seconds
```

---

## 3. React Frontend Static Analysis, Type Check & Production Bundle Build (`TechStore.React`)
- **`npm run lint` (`oxlint` v1.81.0):** Exit Code `0` — `7 warnings`, `0 errors` (`128ms` across `31 files`):
  - `src/context/AuthContext.tsx:72:17` — `react(only-export-components)`
  - `src/context/CartContext.tsx:114:17` — `react(only-export-components)`
  - `src/pages/Products/ProductsPage.tsx:49:5` — `react(set-state-in-effect)`
  - `src/context/CartContext.tsx:50:21` — `react(set-state-in-effect)`
  - `src/components/Navbar.tsx:25:7` — `react(set-state-in-effect)`
  - `src/pages/ProductDetails/ProductDetailsPage.tsx:33:5` — `react(set-state-in-effect)`
  - `src/pages/ProductDetails/ProductDetailsPage.tsx:45:10` — `react(set-state-in-effect)`
- **`npx tsc -b --noEmit` (TypeScript ~6.0.2):** Exit Code `0` — `0 errors`
- **`npx vite build` (Vite v8.3.1, isolated scratch output):** Exit Code `0` (`589ms`, `1,976` modules):
  - `index.html`: `0.80 kB` (`gzip: 0.42 kB`)
  - `assets/index-ckidLfpf.css`: `48.93 kB` (`gzip: 8.79 kB`)
  - `assets/index-szfqcicv.js`: `418.03 kB` (`gzip: 126.52 kB`) — single unsplit JS chunk

---

## 4. NuGet & npm Dependency Vulnerability Scans
- **`dotnet list TechStore.sln package --vulnerable --include-transitive`:**
  - `System.Text.Encodings.Web` `4.5.0` — **Critical** (`GHSA-ghhp-997w-qr28`, via `Microsoft.AspNetCore.Mvc.ViewFeatures 2.1.2` in `TechStore.Entities`)
  - `Microsoft.AspNetCore.Http` `2.1.1` — **High** (`GHSA-hxrm-9w7p-39cc`)
  - `Newtonsoft.Json` `11.0.2` — **High** (`GHSA-5crp-9r3c-p9vr`)
  - `System.Net.Http` `4.3.0` — **High** (`GHSA-7jgj-8wvc-jh57`)
  - `System.Text.RegularExpressions` `4.3.0` — **High** (`GHSA-cmhx-cq75-c4mj`)
  - `SQLitePCLRaw.lib.e_sqlite3` `2.1.10` — **High** (`GHSA-2m69-gcr7-jv3q`)
  - `System.Security.Cryptography.Pkcs` `8.0.1` — **High** (`GHSA-846f-f764-76mx`), **Moderate** (`GHSA-2fmv-rv2c-59x7`)
  - `Microsoft.Build.Tasks.Core` `17.7.2` — **High** (`GHSA-h4j7-5rxr-p4wc`)
  - `MailKit` `4.10.0` — **Moderate** (`GHSA-9j88-vvj5-vhgr`, direct dependency in `TechStore.Utilities`)
  - `MimeKit` `4.10.0` — **Moderate** (`GHSA-g7hc-96xr-gvvx`)
  - `System.Security.Cryptography.Xml` `4.5.0` — **Moderate** (`GHSA-vh55-786g-wjwj`)
  - `NuGet.Packaging` / `NuGet.Protocol` `6.12.1` — **Low** (`GHSA-g4vj-cjjj-v7hg`)
- **`npm audit --omit=dev` (`TechStore.React`):** `6 high severity vulnerabilities`:
  - `follow-redirects` `1.16.0 - 1.16.1` — **High** (`GHSA-q3jh-wrc6-jgq8`, `GHSA-8r9p-f939-6h3c`, `GHSA-mrwp-f3q8-3g9p`)
  - `picomatch` `*` (via `vite` / `tinyglobby` / `fdir`) — **High** (`GHSA-fc5q-39xc-vjpf`)
  - `source-map-js` `1.0.0 - 1.2.1` — **High** (`GHSA-68fv-2mgg-jv7q`)
