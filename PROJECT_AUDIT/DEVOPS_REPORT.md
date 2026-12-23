# DevOps, Infrastructure & Deployment Audit Report (`DEVOPS_REPORT.md`)

**Audit Date:** 2026-11-17  
**DevOps Scorecard Rating:** **38 / 100**

---

## 1. Build, Packaging & Solution Topology

| Check | Status | Evidence & Findings |
| :--- | :---: | :--- |
| `.NET 9` Solution Compilation | **PASS** | `dotnet build TechStore.sln` compiles all 7 `.csproj` projects in `4.79s` (`0` errors, `2` `NU1902` warnings). |
| React SPA Production Build | **PASS (with caveats)** | `npx vite build` succeeds in `589ms`, **but** hardcodes `http://localhost:5292` in JS (`FE-002`) and `/api` without env config. |
| Solution Completeness | **INCOMPLETE** | `TechStore.React` is omitted from `TechStore.sln` and root `README.md` (`DEVOPS-002`, `DEVOPS-004`). |
| CI/CD Pipelines | **MISSING** | `.github/workflows/` is an empty directory — zero automated build, test, lint, or CVE checks (`DEVOPS-001`). |
| Containerization | **MISSING** | Zero `Dockerfile`, `.dockerignore`, or `docker-compose.yml` files exist (`DEVOPS-001`). |
| Health Checks | **MISSING** | Neither `TechStore` nor `TechStore.Api` exposes `/health` liveness/readiness probes (`DEVOPS-001`). |

---

## 2. Environment Configuration, Secrets & Release Safety

1. **Secrets Management Deficiencies (`SEC-005`, `DEVOPS-002`):**
   - Neither `TechStore.csproj` nor `TechStore.Api.csproj` configures `<UserSecretsId>` (`dotnet user-secrets list` fails).
   - Valid-length JWT signing placeholder (`41` bytes) and default `AdminSettings:Password` values (`[REDACTED]`) are committed directly in `appsettings.json`.
   - `TechStore/Properties/PublishProfiles/site67280.pubxml` configures MSDeploy to `site67280.siteasp.net` with `<SiteUrlToLaunchAfterPublish>http://mytechstore.runasp.net/</SiteUrlToLaunchAfterPublish>` (**plaintext HTTP**) and `<_SavePWD>True</_SavePWD>`.
2. **Production Runtime Hazards (`SEC-004`, `SEC-011`, `SEC-014`, `BE-009`):**
   - `TechStore/web.config:48` sets `ASPNETCORE_ENVIRONMENT=Production`.
   - Missing `UseForwardedHeaders()` in both hosts causes global rate-limit DoS behind IIS / reverse proxies (`SEC-011`).
   - Missing Stripe env vars in `TechStore` MVC silently activate `CreateOrderWithoutPayment` free orders in Production (`SEC-004`).
   - Unhandled MVC exceptions in Production route to non-existent `/Home/Error` + 3-byte empty `Error.cshtml` (`BE-009`), while unhandled API exceptions leak raw `exception.Message` (`SEC-014`).
3. **Database Migration Strategy Risk (`DB-001`):**
   - Running `await _context.Database.MigrateAsync()` automatically inside `Program.cs` on startup is unsafe for multi-instance deployments, silently swallows migration errors in `DbInitializer.cs:42-46`, and fails on SQL Express / LocalDB when Full-Text Search is not installed.
4. **Dependency Hygiene & Workspace Bloat (`SEC-013`, `DEVOPS-002`, `DEVOPS-003`):**
   - **Pre-release financial SDK:** `Stripe.net` `51.1.0-beta.1` is used across 3 projects.
   - **Dev/Legacy packages in Production:** `Mvc.Razor.RuntimeCompilation`, `VisualStudio.Web.CodeGeneration.Design` (missing `PrivateAssets="all"`), unused `EF.Sqlite`, and EOL `Mvc.ViewFeatures 2.1.2`.
   - **Workspace Bloat:** Four `publish_output*` directories and two large archives (`publish_output_latest.zip` `139 MB` + `publish_output_new_v2.zip` `76 MB` = **`215 MB+`**) plus 5 orphaned `0`-byte files in root `Areas/` clutter the workspace.
   - **Logging & Monitoring:** Default console logging only (`stdoutLogEnabled="false"` in `web.config:44`); no structured JSON logging, Application Insights / OpenTelemetry, or centralized error tracking (Sentry).
