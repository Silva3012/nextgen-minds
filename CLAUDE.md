# NextGen Minds

AI EdTech web app for children aged 9–12. A child picks interests; an AI generates a hands-on
project ("Quest") that runs through all four pillars; a parent approves it; the child works through
missions, uploads evidence of their work, and builds a portfolio.

Mission: train the next generation of builders and business people.

Full context: the "NextGen Minds — Concept & MVP Blueprint" doc (Build plan tab).
Slices: `docs/IMPLEMENTATION_PLAN.md`. UI reference: `docs/design/` (screens exported from the "NextGen Minds — App screens" Claude Design canvas; read `docs/design/README.md` first).

## Working agreement (read first)

- **Ntsika leads the plan.** Work one milestone at a time, in the order in `docs/IMPLEMENTATION_PLAN.md`.
- We build in **vertical slices**: each slice is one user-visible behaviour through API, data, UI and tests, on one branch and one PR.
- Before starting a milestone, post a short plan (slices, any decision needed) and **wait for approval**.
- Explain every non-obvious technical decision: what, why, and the trade-off. Keep it brief.
- Do not add scope, features or screens that are not in the plan. Suggest them instead.
- **Ask before adding any new dependency** (NuGet or npm), and say why it's needed.
- **Every slice ends with a write-up** in `docs/slices/<slice-id>-<short-name>/writeup.md`, from `docs/slices/_templates/writeup.md`: what was built, why, how it works, and the trade-offs. It is committed on the slice branch and ships in the slice's PR; a slice PR without it is not ready.
- At the end of each milestone: run all tests, list what was built, what's left, and stop.
- Small commits per step. Commit messages: a Conventional Commit type plus a plain sentence about what changed for the user, e.g. `feat: let a parent add a child`, `fix: stop the PIN pad accepting a fifth digit`. Never commit secrets.
- **Git:** one `feature/<slice-id>-<short-name>` branch per slice (e.g. `feature/s1.1-parent-signup`), from `develop`, holding backend + frontend + tests; bug fixes outside a slice use `fix/<short-name>`. One PR per branch into `develop`. **Never merge a PR, never push to `develop` or `main`.** Ntsika merges.

## Orchestration

This repo is built by a team of subagents (`.claude/agents/`: backend, frontend, qa, reviewer) coordinated by the
main session acting as Orchestrator. The playbook is `docs/orchestration/ORCHESTRATION.md`.
- Start every session by reading `docs/orchestration/RUN_STATE.md`.
- Rely only on **Accepted** decisions in `docs/decisions/` (index: `docs/decisions/README.md`, one file per decision).
- Each slice keeps its brief, run log and write-up in its own folder, `docs/slices/<slice-id>-<short-name>/`.
- `/next-slice` runs the loop for the next slice; `/checkpoint` reconciles state and reports status.

## Domain rules (non-negotiable)

1. **Four pillars:** Create (art/design), Discover (science), Engineer (technology), Build (business).
2. **Every Quest has at least one mission per pillar plus a final Show mission**, whatever the child's interests.
   A Quest is only complete with evidence from all four pillars.
3. **AI generates Quests; it never makes the child's work** (no generated drawings, stories, jingles or pitches for the child).
4. **No generated Quest reaches a child without:** schema validation → deterministic rule checks → safety review → adult approval.
5. **Children never hold real credentials.** Picture + PIN, short-lived child session, only on a browser where an adult is signed in.
6. **Minimal child data:** no child email, no photos of the child. Evidence = photos/audio of the *work*.
7. No open-ended AI chat for children. Every AI call uses a versioned prompt template with a narrow purpose.
8. Every AI call is logged (`AiCallLog`): purpose, prompt version, model, tokens, cost, latency, outcome.

## Stack

| Layer | Choice |
| --- | --- |
| Backend | .NET 10, ASP.NET Core **Minimal APIs**, modular monolith, EF Core 10 |
| Database | PostgreSQL 17 via EF Core + Npgsql (Azure Database for PostgreSQL Flexible Server; local: `postgres:17` in Docker) |
| Media | Azure Blob Storage (local: Azurite in Docker), direct upload via short-lived SAS URLs |
| Background work | In-process `BackgroundService` + `System.Threading.Channels` (no queue service yet) |
| AI | Behind `IQuestGenerator`, `ISafetyReviewer`, `ICoach` interfaces; provider chosen in config |
| Frontend | Next.js (App Router, TypeScript), responsive website (phone → laptop), installable PWA |
| Styling | Tailwind CSS with the design tokens below |
| Server state | TanStack Query |
| API contract | OpenAPI from ASP.NET Core → `openapi-typescript` + `openapi-fetch` typed client |
| Tests | xUnit, Testcontainers (PostgreSQL), Playwright (one end-to-end flow) |
| Hosting | Azure Container Apps (backend + frontend), Azure Database for PostgreSQL Flexible Server, Blob, Application Insights |
| Branches / environments | `feature/<slice-id>-<short-name>` (backend + frontend + tests) → one PR → `develop` (default branch, deploys to **staging**); `main` = production, released by Ntsika |
| CI/CD | GitHub Actions: build + test on every PR to `develop`; deploy to staging on merge to `develop`; infrastructure in Bicep |

## Repo layout

Same top-level shape as Silvano Commerce: one repo, backend and frontend side by side.

```
.claude/                       agents (backend, frontend, qa, reviewer) and skills (/next-slice, /checkpoint)
.github/workflows/             CI on PRs to develop; deploy develop → staging; main → production
backend/
  src/NextGenMinds.Api/
    Program.cs                 composition root only
    Modules/
      Families/                sign-up, consent, children, PIN, child sessions
      Quests/                  requests, generation job, validation, safety, library, approval
      Missions/                assignments, mission progress, coach prompts
      Portfolio/               evidence, skills, badges, portfolio, PDF
      Insights/                usage events, AI call log
    Shared/                    tenancy, AI abstractions, Result type, time, errors
  tests/NextGenMinds.UnitTests/
  tests/NextGenMinds.IntegrationTests/
  prompts/                     quest-generator/v1.md, safety-review/v1.md, coach/v1.md
  evals/
    NextGenMinds.Evals/        console runner
    quest-set/                 requests.json (fixed requests), ratings.csv (human ratings)
    reports/
frontend/
  app/                         routes: (parent)/..., (child)/...
  features/                    one folder per backend module: components/, hooks/, api/
  components/                  shared UI only (buttons, layout)
  lib/api/                     generated OpenAPI client — never edit by hand
  e2e/                         Playwright tests
infra/                         Bicep (Container Apps, PostgreSQL Flexible Server, Storage, Key Vault, App Insights)
docs/                          plan, decisions, orchestration
scripts/                       dev helpers (seed data, demo family)
docker-compose.yaml            PostgreSQL + Azurite
CLAUDE.md
README.md
```

### Module rules

- Each module owns its endpoints (`MapXxxEndpoints`), EF configuration, services and DTOs.
- A module must not query another module's tables. Call the other module's public service interface instead.
  (Keeps a future split possible without a rewrite.)
- One `DbContext` for now, with one schema per module (`families.*`, `quests.*`, …).
- Tenancy: every tenant-owned entity has `FamilyId`; enforce with an EF global query filter fed by the current user.

## Engineering standards

These apply to every line of code. The Reviewer blocks a PR that breaks them. Lint, analyzers and formatting are
enforced in CI; the rest is checked in review.

### SOLID, applied pragmatically

| Principle | What it means here |
| --- | --- |
| **S**ingle responsibility | One reason to change per class or component. Endpoints are thin: bind → call a module service → map the `Result` to HTTP. Business rules live in module services/domain types, never in endpoints, EF configuration or React components. |
| **O**pen/closed | Extend by adding, not editing. Each Quest validation rule is its own `IQuestRule`; each badge rule its own `IBadgeRule`; all registered in DI. A new rule is a new class, not a new `if` in a big method. |
| **L**iskov substitution | Every implementation honours its interface's contract: any `IQuestGenerator` returns the same `Result` shapes and error codes, and test fakes behave like the real thing. Never throw `NotImplementedException` from an implementation. |
| **I**nterface segregation | Small, role-based interfaces (`IQuestGenerator`, `ISafetyReviewer`, `ICoach`, `IEvidenceStorage`), not one large service interface. A module's public interface exposes only what other modules need. |
| **D**ependency inversion | Business code depends on abstractions for anything external (AI providers, blob storage, time via `TimeProvider`, email), injected through constructors. No `new` of infrastructure inside business code, no service locator. |

**Don't over-apply it.** No interface for a class with one implementation and no test seam. No generic repository on
top of EF Core: `DbContext` already is the unit of work, so module services use it directly. Prefer the simplest
design that keeps these principles; if an abstraction doesn't remove a real dependency or enable a real test, leave it out.

### C# / .NET

- **Project settings** (`Directory.Build.props`): latest C#, `Nullable` enabled, `TreatWarningsAsErrors`, `AnalysisLevel` `latest-recommended`, `ImplicitUsings`. `dotnet format --verify-no-changes` passes.
- **Naming:** PascalCase for types, methods and properties; camelCase for locals and parameters; `_camelCase` private fields; `I` prefix for interfaces; `Async` suffix for async methods.
- **Structure:** file-scoped namespaces; one public type per file; classes `sealed` unless designed for inheritance; records for DTOs and value objects; primary constructors for dependency injection.
- **Async:** async all the way down. No `.Result`, `.Wait()` or `async void`; pass `CancellationToken` through every async call.
- **Errors:** expected failures return `Result<T>`; exceptions only for the truly exceptional. No `catch (Exception)` except in the global exception handler, which returns `ProblemDetails`.
- **Immutability:** `init`-only properties; expose `IReadOnlyList<T>` / `IReadOnlyCollection<T>`, not `List<T>`.
- **EF Core:** `AsNoTracking()` for reads; project to DTOs with `Select`; no lazy loading; one migration per schema change; never build SQL with string interpolation (use `FromSql` with parameters).
- **Configuration:** options pattern with `ValidateOnStart()`; secrets from user-secrets or Key Vault only.
- **HTTP and lifetimes:** `HttpClient` via `IHttpClientFactory`; never inject a scoped service into a singleton; a `BackgroundService` creates a scope per job.
- **Logging:** `ILogger` with message templates (`"Quest {QuestId} generated"`), never string interpolation. Never log child data, PINs, tokens or secrets.
- **Tests:** xUnit, Arrange–Act–Assert, one behaviour per test, named `Method_Scenario_ExpectedResult`. Don't mock `DbContext`: use Testcontainers integration tests for data access.

### React / Next.js / TypeScript

- **TypeScript:** `strict` on; no `any`; no non-null `!` without a comment saying why it's safe. API types come only from the generated client.
- **Structure:** feature folders that mirror the backend modules: `frontend/features/<feature>/` (`components/`, `hooks/`, `api/`), e.g. `features/quests`. Route files in `app/` stay thin: they compose feature components.
- **Components:** function components; one job each; props typed with a named type; keep files small (split past ~150 lines). Composition over prop drilling deeper than two levels.
- **Server vs client:** Server Components by default; `"use client"` only on the interactive leaves. Fetch on the server where you can; on the client use TanStack Query, **never `useEffect` for data fetching**.
- **State:** keep state local; compute derived values instead of storing them; never copy server data into `useState`.
- **Hooks:** follow the Rules of Hooks; put reusable logic in custom hooks (e.g. `useQuestRequestStatus` for polling).
- **Lists:** stable `key`s from ids, never array indexes for lists that change.
- **Every async view** has loading, empty and error states (`loading.tsx`, `error.tsx`, or the Query states).
- **Styling:** Tailwind classes using the design tokens only; no hard-coded hex values and no inline `style`.
- **Security:** never `dangerouslySetInnerHTML`; render AI-generated text as text.
- **Tooling:** ESLint (`next/core-web-vitals` + `typescript-eslint` strict) and Prettier pass with no warnings.
- **Tests:** unit tests for non-trivial hooks and utilities with Vitest + React Testing Library (decision D-014); Playwright for user flows.

## Other conventions

- Errors: return `Results.Problem(...)` (RFC 7807). No exceptions for expected failures; use a `Result<T>`.
- Validation: request DTOs validated at the endpoint; AI output validated by `QuestValidator` like any untrusted input.
- Config and secrets: `appsettings.json` + user-secrets locally, Key Vault references in Azure. Never hard-code keys.
- Frontend: server components by default; client components only for interaction. No hand-written API types.
- Accessibility: real `<button>`/`<a>`/`<label>`, 44 px minimum touch targets, text contrast ≥ 4.5:1.
- Copy is written for a 9–12-year-old: short sentences, plain words.

## Design tokens (from the Claude Design canvas)

| Token | Value |
| --- | --- |
| Background | `#1C1B12` |
| Surface | `#2A2918` |
| Border / track | `#3A3924`, input border `#4A4930` |
| Text / muted text | `#F5F3E7` / `#C9C5A8` |
| Accent (primary buttons, links) | `#EDEA3A` with `#1C1B12` text |
| Create / Discover / Engineer / Build | `#F28B6B` / `#5CC8C2` / `#7DA9F5` / `#7BD88F` (dark text on these) |
| Warning | `#F2B66B` |
| Fonts | Space Grotesk (headings), Inter (body) |
| Radius | 12 px inputs, 16–24 px cards, pill buttons |
| Layout | top nav bar; max-width 1200 px; main + side panel that stacks below on phones |

## Commands

```
docker compose up -d                                          # PostgreSQL + Azurite
dotnet build backend && dotnet test backend                   # build + all .NET tests
dotnet run --project backend/src/NextGenMinds.Api             # API on https://localhost:7100
dotnet run --project backend/evals/NextGenMinds.Evals         # generator evals → backend/evals/reports/
cd frontend && npm run dev                                    # web on http://localhost:3000
cd frontend && npm run api:generate                           # regenerate typed client from OpenAPI
cd frontend && npx playwright test                            # end-to-end tests
```

Next.js rewrites `/api/*` to the backend, so auth cookies stay same-origin.
