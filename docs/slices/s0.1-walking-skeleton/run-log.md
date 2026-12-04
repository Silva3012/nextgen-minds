# Run log — S0.1 Walking skeleton

> Append-only, newest at the bottom. One entry per step: handoff, QA report, review verdict, decision raised, PR, merge.
> Paste agent outputs in full under their entry; keep the Orchestrator's own notes to one or two lines.

Entry format:

```
## <YYYY-MM-DD HH:MM> — <event>
<one-line summary; link any decision raised: ../../decisions/D-0xx-<name>.md>
<pasted handoff / report / verdict>
```

---

## 2026-12-04 14:30 — Slice started
Ntsika approved starting S0.1. Posted the M0 plan, the S0.1 dependency list, D-014 and a proposal to split the staging deploy into S0.1b; waiting on that approval before code.

## 2026-12-04 14:39 — Plan approved
Ntsika approved the M0 plan, the S0.1 scope (deploy split into S0.1b), the dependency list and D-014 (now Accepted).

## 2026-12-04 15:05 — Backend handoff
Backend done: solution, standards, docker-compose, `GET /health`, OpenAPI; 3 unit + 3 integration tests green. No decisions needed; OpenAPI is public in every environment (trade-off noted).
```
HANDOFF feature/s0.1-walking-skeleton — backend
Status: done
What changed: backend/NextGenMinds.slnx (Api, UnitTests, IntegrationTests); Directory.Build.props + Directory.Packages.props; root .editorconfig;
GET /health → IHealthService → IDatabaseProbe (CanConnectAsync, 3 s timeout), 200 Healthy / 503 Unhealthy, no exception details;
empty AppDbContext (Npgsql, ConnectionStrings:Postgres); ProblemDetails exception handler; OpenAPI at /openapi/v1.json;
docker-compose.yaml (postgres:17 + Azurite). Analyzer choices: CA1716 off (Shared namespace), CA1707 off under tests.
Contract: GET /health → HealthResponse { status, version, database } ("Healthy"|"Unhealthy").
Tests: 3 unit (HealthService), 3 integration (Testcontainers: healthy, DB unreachable → 503 without secrets, OpenAPI lists /health).
Packages: Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4, Microsoft.AspNetCore.OpenApi 10.0.15, Microsoft.AspNetCore.Mvc.Testing 10.0.15,
Microsoft.NET.Test.Sdk 18.12.0, xunit 2.9.3, xunit.runner.visualstudio 3.1.5, Testcontainers.PostgreSql 4.17.0.
Decisions needed: none.
Notes for QA: integration tests need Docker; black-holed DB host (timeout path) is untested; compose not started by backend.
```

## 2026-12-04 15:20 — Frontend handoff
Frontend done: Next.js 16 app, tokens, top nav, health card on `/`; lint/typecheck/13 tests/build green; verified healthy, unhealthy and unreachable against the live API. Flags: backend has no `http` launch profile (routed to backend); TypeScript pinned to 5.9.3 for peer ranges; `@testing-library/dom` added as the required peer of `@testing-library/react`.
```
HANDOFF feature/s0.1-walking-skeleton — frontend
Status: done
What changed: Next.js 16 App Router, TS strict, ESLint flat (core-web-vitals + typescript-eslint strict + prettier), Prettier;
api:generate → frontend/lib/api/schema.d.ts (100% generated); client factory in lib/apiClient.ts (openapi-fetch, no-store);
Tailwind v4 tokens as @theme in app/globals.css (only place with hex); next/font Space Grotesk + Inter;
layout with brand-only top nav; page.tsx dynamic Server Component → features/health (getHealth, toHealthView, HealthStatus); loading.tsx, error.tsx;
next.config.ts rewrites /api/:path* → API_BASE_URL; Vitest + RTL + jsdom, 13 tests.
Screens/routes: / (layout + tokens from 03-home.html; status card has no mockup).
Contract gaps: none.
Checks: lint, typecheck, test (13), build, format:check green. Live check: Healthy / Unhealthy (Postgres down) / unreachable (API down); /api/health rewrite works.
Packages: next 16.5.0, react 19.3.1, react-dom 19.3.1, openapi-fetch 0.17.0; dev: typescript 5.9.3, @types/node 26.6.11, @types/react 19.3.3,
@types/react-dom 19.3.0, tailwindcss 4.3.5, @tailwindcss/postcss 4.3.5, eslint 9.39.5, eslint-config-next 16.5.0, typescript-eslint 8.74.0,
prettier 3.10.2, eslint-config-prettier 10.1.9, openapi-typescript 7.13.0, vitest 5.1.2, @testing-library/react 16.3.3, @testing-library/dom 10.4.2,
@testing-library/jest-dom 8.0.0, jsdom 31.0.1, @vitejs/plugin-react 6.3.1.
Notes for QA: phone + laptop widths; three states; API_BASE_URL respected; api:generate needs the API running.
```

## 2026-12-04 15:30 — Backend follow-up handoff (CI + launch profile)
Added the `http` launch profile and `.github/workflows/ci.yml` with jobs `backend`, `frontend`, `api-client`; each job's commands pass locally. Action versions (checkout@v5, setup-dotnet@v5, setup-node@v5, cache@v4) are only proven by the first run on GitHub.
```
HANDOFF feature/s0.1-walking-skeleton — backend
Status: done
What changed: launchSettings `http` profile (http://localhost:5100, Development);
ci.yml on pull_request → develop + workflow_dispatch, contents: read, per-PR concurrency;
backend: setup-dotnet 10.0.x, NuGet cache, restore, build, format --verify-no-changes, test (Testcontainers on runner Docker);
frontend: node 22, npm ci, format:check, lint, typecheck, test, build;
api-client: start API without DB, api:generate, git diff --exit-code frontend/lib/api.
Checks for the ruleset: CI / backend, CI / frontend, CI / api-client.
Tests: all job commands run locally and pass; generator output deterministic.
Decisions needed: none.
```

## 2026-12-04 15:45 — QA round 1: FAIL
All criteria pass except one minor backend defect: the 3 s health probe timeout is not honoured when the DB host accepts TCP but never answers (Npgsql's 15 s connect timeout wins). QA added `HealthEndpointResilienceTests.cs` (503 body shape passes; never-answers test committed with Skip). Routed to backend.
```
QA feature/s0.1-walking-skeleton
Verdict: FAIL
Criteria: compose up (postgres healthy, azurite up) pass; build/format pass; /health 200 pass; /health 503 refused-connection pass, black-holed host FAIL (30.5 s with Timeout=30);
OpenAPI + api:generate pass (diff clean); frontend lint/typecheck/test 13/13/build pass; home page nav, card, tokens pass in all three states;
/api rewrite pass; CI workflow pass by inspection (action versions unproven until first run); responsive at 390 px and 1280 px, no overflow.
Domain rules checked: none touched; no secrets in 503 body; tokens only; generated client current.
Tests added: backend/tests/NextGenMinds.IntegrationTests/HealthEndpointResilienceTests.cs (d135790).
Results: unit 3/3; integration 4 pass + 1 skipped (defect); frontend all green.
Defects: 1. backend (minor): DatabaseProbe timeout ineffective during the Npgsql handshake; enforce it outside the driver (WaitAsync) or set a low connection Timeout for the probe.
```

## 2026-12-04 15:55 — Backend fix for QA defect 1
`DatabaseProbe` now opens its own unpooled `NpgsqlConnection` with `Timeout=3`, so the driver aborts a hung handshake itself (no abandoned background task). Client-disconnect cancellation still propagates. QA's hang test un-skipped.

## 2026-12-04 15:57 — QA round 2: PASS
Re-ran the defect check: `dotnet test backend` unit 3/3, integration 5/5 (0 skipped, hang test passes in ~3 s); `dotnet format --verify-no-changes` clean. Frontend unchanged since round 1 PASS.

## 2026-12-04 16:05 — Review round 1: CHANGES REQUESTED
One blocking item: `IHealthService` had one implementation and no test seam (CLAUDE.md "Don't over-apply it"). Non-blocking items 2, 4 and 6 applied as well; 3, 5 and 7 carried into the write-up and S0.1b. No decisions to record. `@testing-library/dom` judged covered as a required peer; named in the PR.
Note: the backend handoff above says `CanConnectAsync`; the 15:55 fix replaced that with a direct `NpgsqlConnection` (`Timeout=3`).
```
REVIEW feature/s0.1-walking-skeleton
Verdict: CHANGES REQUESTED
Blocking: 1. backend — Shared/Health/IHealthService.cs — interface with one implementation, no test seam — delete it, register HealthService directly.
Non-blocking: 1. @testing-library/dom covered (required peer); name it in the PR. 2. DatabaseProbe should take IConfiguration, not AppDbContext.
3. Options + ValidateOnStart for the connection string when S1.1 adds data access. 4. Move the unreachable test out of the Testcontainers class; share CreateFactory.
5. next.config rewrites bake API_BASE_URL at build time; handle in S0.1b. 6. Rename error.tsx component Error → ErrorPage.
7. Action versions unproven until the first PR run; confirm check names before the ruleset. 8. Docs fixes (timestamps, handoff note, backticks). 9. Write-up after APPROVE.
Decisions to record: none (OpenAPI public is allowed by D-008; note the trade-off).
```

## 2026-12-04 16:15 — Review fixes
Backend: removed `IHealthService` (HealthService sealed, registered directly); `DatabaseProbe` takes `IConfiguration`; unreachable test moved to `HealthEndpointResilienceTests`, shared `HealthTestFactory`. Frontend: `ErrorPage` rename (83efcad). Backend unit 3/3, integration 5/5; frontend all checks green.

## 2026-12-04 16:25 — Review round 2: APPROVE
Blocking item fixed; no new problems. Non-blocking notes (unused `AppDbContext` until S1.1, options + `ValidateOnStart` in S1.1, build-time `API_BASE_URL` and CI action versions for S0.1b) carried into the write-up. `IHealthService` in the backend handoff above was removed in the review fixes.

## 2026-12-04 16:30 — Write-up
[writeup.md](writeup.md) added.

## 2026-12-04 16:40 — PR opened
[PR #4](https://github.com/Silva3012/nextgen-minds/pull/4) to `develop`, assigned to Ntsika.

## 2026-12-04 16:50 — CI fix
First GitHub run: `backend` failed on CA2026 (newer runner SDK than local 10.0.115) in a test file; fixed with `JsonElement.Parse` (00d6bcf). `actions/cache` bumped to v5 (v4 runs on deprecated Node 20).
