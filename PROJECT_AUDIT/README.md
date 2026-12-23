# TechStore — Independent Software Engineering Audit Suite (`PROJECT_AUDIT/`)

**Audit Date:** 2026-11-17  
**Overall Project Quality Score:** **45 / 100**  
**Total Issues Documented:** **60** (`11` Critical, `22` High, `18` Medium, `6` Low, `3` Informational)

---

## Directory Navigation Guide

### 1. Executive & Capstone Reports
- [`EXECUTIVE_SUMMARY.md`](./EXECUTIVE_SUMMARY.md) — Leadership overview, risk matrix, 0–100 scorecard, and immediate release verdict.
- [`FINAL_AUDIT_REPORT.md`](./FINAL_AUDIT_REPORT.md) — Complete cross-functional synthesis, scorecard evidence/limitations, and Top 10 fixes.
- [`PROJECT_OVERVIEW.md`](./PROJECT_OVERVIEW.md) — Discovered 8-module architecture, Mermaid system diagram, and MVC vs API/React feature parity matrix.
- [`ISSUES_REGISTER.md`](./ISSUES_REGISTER.md) — Master index of all 60 uniquely numbered issues (`SEC-*`, `BE-*`, `FE-*`, `UX-*`, `QA-*`, `DB-*`, `PERF-*`, `DEVOPS-*`, `A11Y-*`).
- [`TEST_RESULTS.md`](./TEST_RESULTS.md) — Consolidated build, unit test, lint, type-check, vulnerability scan, and live browser QA summary.

### 2. Specialized Domain Reports
- [`SECURITY_REPORT.md`](./SECURITY_REPORT.md) — OWASP Top 10 review (`28/100`), confirmed vs potential vs config classification, redaction & hardening plan.
- [`BACKEND_REPORT.md`](./BACKEND_REPORT.md) — Architecture, SOLID, DI, Stripe payment/refund lifecycle, concurrency, and MVC/API controller audit (`48/100`).
- [`FRONTEND_REPORT.md`](./FRONTEND_REPORT.md) — `TechStore.React` SPA + MVC client script audit, API contract mismatches, state & routing (`45/100`).
- [`UI_UX_REPORT.md`](./UI_UX_REPORT.md) — Visual consistency, mobile `375x812` & desktop `1280x800` live browser inspection, dead controls (`56/100`).
- [`DATABASE_REPORT.md`](./DATABASE_REPORT.md) — EF Core schema, LocalDB Full-Text Search migration failure (`IsFullTextInstalled = 0`), cascades & indexes (`46/100`).
- [`PERFORMANCE_REPORT.md`](./PERFORMANCE_REPORT.md) — Measured bundle/build metrics vs code-verified SQL full-table/N+1 bottlenecks (`55/100`).
- [`DEVOPS_REPORT.md`](./DEVOPS_REPORT.md) — CI/CD, Docker, health checks, secrets management, publish profiles & package hygiene (`38/100`).
- [`ACCESSIBILITY_REPORT.md`](./ACCESSIBILITY_REPORT.md) — WCAG 2.1 Level A/AA conformance matrix, live keyboard focus trap & contrast audit (`44/100`).

### 3. Classified Issue Specifications (`issues/`)
- [`issues/CRITICAL.md`](./issues/CRITICAL.md) — Full 17-field documentation for all **11 Critical** issues.
- [`issues/HIGH.md`](./issues/HIGH.md) — Full documentation for all **22 High** issues.
- [`issues/MEDIUM.md`](./issues/MEDIUM.md) — Full documentation for all **18 Medium** issues.
- [`issues/LOW.md`](./issues/LOW.md) — Full documentation for all **6 Low** issues.
- [`issues/INFORMATIONAL.md`](./issues/INFORMATIONAL.md) — **3 Informational** security, database, and architecture observations.

### 4. Detailed QA & Build Logs (`test-results/` & `evidence/`)
- [`test-results/backend-tests.md`](./test-results/backend-tests.md) — xUnit execution (`34` passed, `1` failed) & coverage gap analysis.
- [`test-results/frontend-tests.md`](./test-results/frontend-tests.md) — `oxlint` (`7` warnings), `tsc` (`0` errors), and missing SPA test runner findings.
- [`test-results/integration-tests.md`](./test-results/integration-tests.md) — `EF.InMemory` limitations, API-to-SPA contract verification, and DB safety constraints.
- [`test-results/e2e-tests.md`](./test-results/e2e-tests.md) — Live browser E2E inspection across 7 routes/states on `http://localhost:5173`.
- [`test-results/build-results.md`](./test-results/build-results.md) — `.NET 9` solution and Vite production bundle build verification.
- [`evidence/test-outputs/raw-build-test-audit-output.md`](./evidence/test-outputs/raw-build-test-audit-output.md) — Raw CLI outputs (`dotnet build`, `dotnet test`, `dotnet list package --vulnerable`, `oxlint`, `npm audit`, `vite build`).
- [`evidence/logs/database-and-browser-audit-log.md`](./evidence/logs/database-and-browser-audit-log.md) — Read-only EF migration history, `sqlcmd` `IsFullTextInstalled = 0` proof, and browser DOM/console logs.
- [`evidence/screenshots/react-mobile-register-and-navbar.png`](./evidence/screenshots/react-mobile-register-and-navbar.png) — Host-verified `375x812` mobile screenshot showing navbar search truncation and 2-column form squeeze.

### 5. Actionable Remediation Guides (`remediation/`)
- [`remediation/PRIORITY_PLAN.md`](./remediation/PRIORITY_PLAN.md) — Phased execution roadmap (Immediate -> High -> Medium -> Low) with fix dependencies.
- [`remediation/QUICK_WINS.md`](./remediation/QUICK_WINS.md) — 12 surgical fixes (< 30 min each) resolving 7 Critical/High security flaws and unblocking core workflows.
- [`remediation/TECHNICAL_RECOMMENDATIONS.md`](./remediation/TECHNICAL_RECOMMENDATIONS.md) — Reference architecture patterns for Stripe webhooks/sagas, JWT refresh tokens, LocalDB FTS fallback, and CI/CD.
