# S0.1 — Walking skeleton

| | |
| --- | --- |
| Milestone | M0 |
| Branch / PR | `feature/s0.1-walking-skeleton` / PR to `develop` (linked in the run log) |
| User story | As Ntsika (the developer), I can run the API and the website locally and see the home page report a healthy API and database, and every PR to `develop` is checked automatically, so that every later slice has a working base. |
| Relevant decisions | [D-001](../../decisions/D-001-modular-monolith.md), [D-002](../../decisions/D-002-minimal-apis.md), [D-007](../../decisions/D-007-responsive-website.md), [D-008](../../decisions/D-008-api-contract.md), [D-013](../../decisions/D-013-vertical-slices.md), [D-014](../../decisions/D-014-engineering-standards-and-frontend-tests.md), [D-015](../../decisions/D-015-postgresql.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | — |

## What was built

- **User-visible:** the home page (`/`) shows the top nav and a status card: "All good" with the API version and database state, "Something is wrong" when the database is down, or "We can't reach the app" when the API is down.
- **Backend:** a .NET 10 solution (`backend/NextGenMinds.slnx`) with the API, a unit-test project and an integration-test project. `GET /health` returns `{ status, version, database }` with `200` or `503`. OpenAPI is published at `/openapi/v1.json`. A ProblemDetails exception handler is in place. `AppDbContext` is registered but has no tables yet. `docker-compose.yaml` runs PostgreSQL 17 and Azurite.
- **Standards:** `Directory.Build.props` (latest C#, nullable, warnings as errors, `latest-recommended` analyzers, code style enforced in the build), `Directory.Packages.props` (all NuGet versions in one place), and a root `.editorconfig`.
- **Frontend:** a Next.js 16 App Router app in TypeScript strict mode. It has Tailwind v4 with the design tokens, Space Grotesk and Inter fonts, ESLint (strict) with Prettier, a typed client generated from OpenAPI, the `/api/*` rewrite to the backend, and the `features/health` folder.
- **CI:** `.github/workflows/ci.yml` runs on every PR to `develop` with three jobs: `backend` (build, format check, tests), `frontend` (format, lint, typecheck, tests, build) and `api-client` (fails if the committed client is out of date with the API).
- **Tests:** 3 backend unit tests (`HealthService`), 5 integration tests (healthy against a real PostgreSQL in Testcontainers; 503 with no secrets when the DB refuses connections; exact 503 body shape; 503 within the timeout when the DB accepts the connection but never answers; OpenAPI lists `/health`), and 13 frontend tests (Vitest + React Testing Library) for the response mapping and the three card states.

## Why

Plan entry M0 / S0.1. Nothing user-facing can be built until the API, the database, the website and CI exist and talk
to each other. This slice proves the whole path, browser → Next.js → API → PostgreSQL, with the smallest possible
behaviour, and it sets the patterns every later slice copies: thin endpoints, an interface only where there is a test
seam, tokens-only styling, and generated API types.

The staging deploy was split out into **S0.1b** (approved by Ntsika on 2026-12-04). It needs an Azure subscription and
GitHub OIDC secrets first, and keeping it separate lets this PR land and be reviewed now.

## How it works

### Data flow

```mermaid
sequenceDiagram
  participant B as Browser
  participant N as Next.js (page.tsx, server)
  participant A as API GET /health
  participant P as PostgreSQL
  B->>N: GET /
  N->>A: GET /health (openapi-fetch, no cache)
  A->>P: open connection (Timeout = 3 s, no pooling)
  P-->>A: ok / refused / no answer
  A-->>N: 200 Healthy or 503 Unhealthy + { status, version, database }
  N-->>B: HTML with the status card (or "can't reach the app" if the call threw)
```

1. `app/page.tsx` is a dynamic Server Component. It calls `getHealthView()` (`features/health/api/getHealth.ts`), which uses the typed client from `lib/apiClient.ts`.
2. The endpoint in `Shared/Health/HealthEndpoints.cs` binds `HealthService` and maps the result to `200` or `503`.
3. `HealthService` asks `IDatabaseProbe` whether the database is reachable and reads the version from the assembly's informational version (without the `+commit` suffix).
4. `DatabaseProbe` opens its own unpooled `NpgsqlConnection` with `Timeout = 3`. Refused, failed or timed-out connections become "Unhealthy". If the browser goes away mid-request, cancellation propagates instead of being reported as unhealthy.
5. Back in Next.js, a `503` body arrives as openapi-fetch's `error`. `isHealthResponse` checks its shape at runtime, and `toHealthView` turns it into `healthy`, `unhealthy` or `unreachable`. `HealthStatus` renders that.

Browser code can also call the API through `/api/*`, which Next.js rewrites to `API_BASE_URL`. This keeps future auth cookies same-origin (D-003).

### Key files

| File | Role |
| --- | --- |
| `backend/src/NextGenMinds.Api/Program.cs` | Composition root: services, exception handler, OpenAPI, endpoint mapping |
| `backend/src/NextGenMinds.Api/Shared/Health/HealthEndpoints.cs` | Thin `GET /health` endpoint |
| `backend/src/NextGenMinds.Api/Shared/Health/HealthService.cs` | Builds the health answer |
| `backend/src/NextGenMinds.Api/Shared/Health/DatabaseProbe.cs` | Bounded database reachability check |
| `backend/tests/NextGenMinds.IntegrationTests/` | `HealthEndpointTests` (Testcontainers), `HealthEndpointResilienceTests`, shared `HealthTestFactory` |
| `docker-compose.yaml` | Local PostgreSQL 17 + Azurite |
| `frontend/app/page.tsx`, `app/layout.tsx` | Home page and top-nav layout |
| `frontend/app/globals.css` | Design tokens (`@theme`): the only place hex values live |
| `frontend/features/health/` | `getHealth.ts`, `healthView.ts` (pure mapping + guard), `HealthStatus.tsx` and tests |
| `frontend/lib/api/schema.d.ts` | Generated from OpenAPI, never edited by hand |
| `frontend/lib/apiClient.ts` | Hand-written client factory, kept outside `lib/api/` so that folder stays 100% generated |
| `.github/workflows/ci.yml` | PR checks: `backend`, `frontend`, `api-client` |

### Domain and safety rules enforced

No child data, Quests or sessions exist yet, so rules 1–8 are not touched. Relevant standards that are enforced:
the 503 body never includes exception text or the connection string (tested), and nothing logs the connection string.
The frontend uses design tokens only (no hex values or inline styles outside `globals.css`) and renders API text as text.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Health lives in `Shared/Health`, not a module | A `Modules/Platform` module | Health is a platform concern, not a domain module; no empty module folders | Revisit if more platform endpoints appear |
| `DatabaseProbe` opens its own unpooled `NpgsqlConnection` with `Timeout=3` | EF `CanConnectAsync` with a cancellation token (the brief's plan) | QA found the token isn't honoured during Npgsql's startup handshake, so a hung DB took 15–30 s. The driver timeout bounds the whole open and leaves no background task | It checks reachability and login only, not EF configuration; each call pays a full connect (fine at health-check frequency) |
| No `IHealthService` interface | Interface + implementation | One implementation and no test seam (CLAUDE.md "Don't over-apply it"); `IDatabaseProbe` is the real seam | Add an interface only if a second implementation or seam appears |
| OpenAPI published in every environment | Development only | CI's `api-client` job and client generation need it; D-008 allows it; it lists only endpoints and DTOs | Revisit in S0.1b or when auth lands, if staging/production should hide it |
| Health fetched on the server, no TanStack Query | Client-side query | Server Components by default; one less dependency now | TanStack Query arrives with the first interactive slice |
| Manual end-to-end walk-through, no Playwright | Playwright test now | Ntsika held Playwright back until a slice needs a user flow | First user-flow slice adds it |
| TypeScript 5.9.3 | TypeScript 7.x | `typescript-eslint`, `openapi-typescript` and `eslint-config-next` peer ranges don't accept 7 yet | Upgrade when those packages support it |
| NuGet cache keyed on `Directory.Packages.props` + csproj hashes | Lock files (`packages.lock.json`) | Simpler; no lock-file workflow to maintain yet | Switch if restore drift becomes a problem |

## Known limitations and follow-ups

- **S0.1b (next):** staging deploy with Bicep and a deploy workflow. Next.js evaluates `rewrites()` at build time, so `API_BASE_URL` is baked into the build; S0.1b must set it at build time or use standalone output with a runtime value.
- **CI is unproven on GitHub until this PR's first run.** The action versions (`checkout@v5`, `setup-dotnet@v5`, `setup-node@v5`, `cache@v4`) were chosen without network access to confirm them.
- **Ruleset:** once the first run is green, require the checks `CI / backend`, `CI / frontend` and `CI / api-client` on `develop`.
- `AppDbContext` is registered but unused until S1.1 adds the first table. S1.1 should also bind the connection string through the options pattern with `ValidateOnStart()`.
- The nav shows only the brand. Home / New project / My projects links arrive with their slices.
- `@testing-library/dom` was added as the required peer of the approved `@testing-library/react`.
- ESLint 9 prints a deprecation notice on install; a move to the next major can be a later decision.

## How to try it

```
docker compose up -d
dotnet run --project backend/src/NextGenMinds.Api --launch-profile http   # http://localhost:5100/health
cd frontend && npm ci && npm run dev                                       # http://localhost:3000
```

- Open http://localhost:3000: the card says "All good" with version `1.0.0`.
- `docker compose stop postgres` and reload: "Something is wrong" (the API returns `503`).
- Stop the API and reload: "We can't reach the app".
- Regenerate the client after an API change: `npm run api:generate` (API must be running).
