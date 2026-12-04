# Decisions

The single record of every technical and product decision. Agents may rely only on **Accepted** entries.
The Orchestrator drafts entries as **Proposed**; Ntsika accepts or rejects them. Never edit an accepted
decision: add a new one that supersedes it.

| ID | Decision | Status |
| --- | --- | --- |
| D-001 | Modular monolith on .NET 10 | Accepted |
| D-002 | ASP.NET Core Minimal APIs, endpoints mapped per module | Accepted |
| D-003 | Adult cookie auth (ASP.NET Core Identity); Next.js proxies `/api` for same-origin cookies; separate short-lived child session | Accepted |
| D-004 | Quest generation as an in-process background job (`Channel<T>` + `BackgroundService`), client polls | Accepted |
| D-005 | AI output via structured JSON output, then deterministic C# validation, retries with reasons (max 3), safety review | Accepted |
| D-006 | Four pillars (Create, Discover, Engineer, Build) + Show in every Quest | Accepted |
| D-007 | Responsive website (phone → laptop), installable PWA; no mobile-app shell | Accepted |
| D-008 | OpenAPI → `openapi-typescript` + `openapi-fetch` typed client | Accepted |
| D-009 | Local dev with SQL Server and Azurite in Docker | Superseded by D-015 |
| D-010 | LLM provider for generation and safety review | **Proposed** |
| D-011 | Branching: `feature/*` → PR → `develop` (default); agents never merge | Accepted |
| D-012 | Azure environments: staging from `develop`, production from `main` | Accepted |
| D-014 | Engineering standards (SOLID, C#, React) in `CLAUDE.md`; Vitest + React Testing Library for frontend unit tests | **Proposed** |
| D-013 | Vertical slices: one branch + one PR per slice (backend + frontend + tests) in one repo; supersedes the per-task branch in D-011 | Accepted |
| D-015 | Database is PostgreSQL (EF Core + Npgsql; Azure Database for PostgreSQL Flexible Server); supersedes the SQL Server part of D-009 | Accepted |

---

## D-001 — Modular monolith on .NET 10
**Status:** Accepted · **Date:** 2026-11-24
**Context:** One developer, a pilot of 10–20 families.
**Decision:** One deployable ASP.NET Core app with modules (Families, Quests, Missions, Portfolio, Insights); no cross-module table access.
**Consequences:** Simple to run and deploy; modules can be split later if one needs to scale on its own.

## D-002 — Minimal APIs
**Status:** Accepted · **Date:** 2026-11-24
**Decision:** Each module exposes `MapXxxEndpoints`; no MVC controllers.
**Why:** Less ceremony, keeps endpoints next to their module.

## D-003 — Authentication
**Status:** Accepted · **Date:** 2026-11-24
**Decision:** Adults use ASP.NET Core Identity with cookies. Next.js rewrites `/api/*` to the API so the browser sees one origin.
Children get a separate short-lived cookie (`ChildId` claim) issued by PIN only when an adult session exists in the same browser; 5 wrong PINs → 10-minute lockout.
**Why:** No tokens in browser storage; children never hold real credentials.

## D-004 — Background generation
**Status:** Accepted · **Date:** 2026-11-24
**Decision:** `POST /quest-requests` returns `202`; a `BackgroundService` reads a `Channel<T>`; unfinished requests are re-queued on startup.
**Why:** Generation takes seconds and may retry; long HTTP requests fail on mobile data. **Revisit:** move to Azure Service Bus when volume grows.

## D-005 — AI output handling
**Status:** Accepted · **Date:** 2026-11-24
**Decision:** Generator uses the provider's structured/JSON-schema output; `QuestValidator` applies deterministic rules; failures are fed back for up to 3 attempts; a second model call performs a safety review; prompts are versioned files.
**Why:** Model output is untrusted input; safety rules must be testable.

## D-006 — Four pillars
**Status:** Accepted · **Date:** 2026-11-24
**Decision:** Every Quest has ≥ 1 mission each for Create, Discover, Engineer, Build, plus one final Show; completion needs evidence from all four.

## D-007 — Responsive website
**Status:** Accepted · **Date:** 2026-11-24
**Decision:** Next.js responsive site with a top nav and main + side-panel layout that stacks on phones; installable as a PWA.

## D-008 — API contract
**Status:** Accepted · **Date:** 2026-11-24
**Decision:** The API publishes OpenAPI; `frontend/lib/api` is generated with `openapi-typescript` + `openapi-fetch` and never hand-edited.

## D-009 — Local development
**Status:** Superseded by D-015 · **Date:** 2026-11-24
**Decision:** `docker-compose.yaml` runs SQL Server 2022 and Azurite; integration tests use Testcontainers.

## D-010 — LLM provider
**Status:** Proposed · **Date:** 2026-11-24
**Context:** Needed for M0-06. Provider sits behind `IQuestGenerator` / `ISafetyReviewer`, so it can be swapped later.
**Options:** (a) Anthropic API (b) Azure OpenAI (c) other.
**Criteria:** structured output support, quality on isiXhosa, cost per Quest, data handling terms for children's data, Azure fit.
**Decision:** _Ntsika to decide._

## D-011 — Branching strategy
**Status:** Accepted · **Date:** 2026-11-24 · **Raised by:** Ntsika
**Decision:** Each task is a `feature/<task-id>` branch from `develop`. PRs target `develop`, the default branch. Only Ntsika merges PRs;
agents and the Orchestrator never merge and never push to `develop` or `main`. `develop` and `main` are protected (PR + passing CI).
**Consequences:** Agent worktrees start from `develop` automatically. A task is `done` only once its PR is merged.

## D-012 — Environments
**Status:** Accepted · **Date:** 2026-11-24 · **Raised by:** Ntsika
**Decision:** Hosting on Azure. Merging to `develop` deploys to staging. `main` is production, released by Ntsika.
**Consequences:** Milestones are signed off on staging. Production deploys need a manual approval in GitHub Actions.

## D-013 — Vertical slices
**Status:** Accepted · **Date:** 2026-11-24 · **Raised by:** Ntsika · **Supersedes:** the "branch per task" part of D-011
**Decision:** Work is planned and delivered as vertical slices. Each slice is one `feature/<slice-id>-<short-name>` branch from `develop`
containing backend, frontend and tests, delivered as one PR into `develop`. Backend (`backend/`) and frontend (`frontend/`) live in one repo, laid out like Silvano Commerce (`backend/`, `frontend/`, `infra/`, `docs/`, `scripts/`, `.github/workflows/`).
Inside a slice the order is Backend (contract first) → Frontend → QA → Reviewer; one slice in flight at a time.
**Consequences:** Every merge is demoable on staging; no half-built features on `develop`. Backend and frontend don't run in
parallel within a slice. M0 is a walking skeleton + generator spike rather than user-facing slices.

## D-014 — Engineering standards and frontend unit tests
**Status:** Proposed · **Date:** 2026-12-04 · **Raised by:** Ntsika (standards), Orchestrator (test tooling)
**Context:** Ntsika requires SOLID and C#/React best practices. The standards are now in `CLAUDE.md`. Frontend logic
(polling hooks, form validation, formatting) needs unit tests faster than Playwright.
**Options:** (a) Vitest + React Testing Library — fast, fits Next.js/TypeScript (b) Jest + React Testing Library — older, slower ESM setup (c) Playwright only.
**Recommendation:** (a).
**Decision:** _Ntsika to accept._ The standards themselves apply immediately; only the test tooling waits on this.
**Consequences:** Two new dev dependencies (`vitest`, `@testing-library/react`); CI runs `npm test`.

## D-015 — Database is PostgreSQL
**Status:** Accepted · **Date:** 2026-12-04 · **Raised by:** Ntsika · **Supersedes:** the SQL Server part of D-009 and Azure SQL in the stack
**Decision:** The database is PostgreSQL 17. The API uses EF Core 10 with the Npgsql provider
(`Npgsql.EntityFrameworkCore.PostgreSQL`). Local dev: `docker-compose.yaml` runs `postgres:17` and Azurite.
Integration tests use Testcontainers (`Testcontainers.PostgreSql`). Azure: Azure Database for PostgreSQL Flexible Server (Burstable tier for staging).
One `DbContext` with one schema per module (`families`, `quests`, …) is unchanged; PostgreSQL supports schemas natively.
**Consequences:** No vendor lock-in to SQL Server and a cheaper local image. Flexible Server has no serverless auto-pause like
Azure SQL serverless, so staging pays for a small always-on server (it can be stopped by hand). Raw SQL, if ever needed,
is PostgreSQL dialect; still only through parameterised `FromSql`. The NuGet packages are added in S0.1 when the code is written.

---

### Template
```
## D-0xx — <title>
**Status:** Proposed · **Date:** <date> · **Raised by:** <agent/task>
**Context:** <why a decision is needed>
**Options:** <a / b / c with trade-offs>
**Recommendation:** <option + why>
**Decision:** <filled in when accepted>
**Consequences:** <what changes>
```
