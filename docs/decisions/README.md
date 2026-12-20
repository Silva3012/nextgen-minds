# Decisions

Every technical and product decision, one file each. Agents may rely only on **Accepted** entries.
The Orchestrator drafts a new decision as **Proposed** from [`_TEMPLATE.md`](_TEMPLATE.md) and adds a row here;
Ntsika accepts or rejects it. Never edit an accepted decision: add a new one that supersedes it, and mark the old one
`Superseded by D-0xx` (here and in its file).

File name: `D-<nnn>-<short-name>.md`, numbered in order. A decision raised during a slice names that slice in
**Raised in**, and the slice's `run-log.md` links to it.

| ID | Decision | Summary | Status |
| --- | --- | --- | --- |
| D-001 | [Modular monolith on .NET 10](D-001-modular-monolith.md) | Modular monolith on .NET 10 | Accepted |
| D-002 | [Minimal APIs](D-002-minimal-apis.md) | ASP.NET Core Minimal APIs, endpoints mapped per module | Accepted |
| D-003 | [Authentication](D-003-authentication.md) | Adult cookie auth (ASP.NET Core Identity); Next.js proxies `/api` for same-origin cookies; separate short-lived child session | Accepted |
| D-004 | [Background generation](D-004-background-generation.md) | Quest generation as an in-process background job (`Channel<T>` + `BackgroundService`), client polls | Accepted |
| D-005 | [AI output handling](D-005-ai-output-handling.md) | AI output via structured JSON output, then deterministic C# validation, retries with reasons (max 3), safety review | Accepted |
| D-006 | [Four pillars](D-006-four-pillars.md) | Four pillars (Create, Discover, Engineer, Build) + Show in every Quest | Accepted |
| D-007 | [Responsive website](D-007-responsive-website.md) | Responsive website (phone → laptop), installable PWA; no mobile-app shell | Accepted |
| D-008 | [API contract](D-008-api-contract.md) | OpenAPI → `openapi-typescript` + `openapi-fetch` typed client | Accepted |
| D-009 | [Local development](D-009-local-development.md) | Local dev with SQL Server and Azurite in Docker | Superseded by D-015 |
| D-010 | [LLM provider](D-010-llm-provider.md) | Anthropic API; Claude Haiku 5.5 by default for generation and safety review | **Accepted** |
| D-011 | [Branching strategy](D-011-branching-strategy.md) | Branching: `feature/*` → PR → `develop` (default); agents never merge | Accepted |
| D-012 | [Environments](D-012-environments.md) | Azure environments: staging from `develop`, production from `main` | Accepted |
| D-013 | [Vertical slices](D-013-vertical-slices.md) | Vertical slices: one branch + one PR per slice (backend + frontend + tests) in one repo; supersedes the per-task branch in D-011 | Accepted |
| D-014 | [Engineering standards and frontend unit tests](D-014-engineering-standards-and-frontend-tests.md) | Engineering standards (SOLID, C#, React) in `CLAUDE.md`; Vitest + React Testing Library for frontend unit tests | Accepted |
| D-015 | [Database is PostgreSQL](D-015-postgresql.md) | Database is PostgreSQL (EF Core + Npgsql; Azure Database for PostgreSQL Flexible Server); supersedes the SQL Server part of D-009 | Accepted |
| D-016 | [Staging hosting on Azure](D-016-staging-hosting.md) | South Africa North; GHCR (public images); OIDC with Contributor on the resource group; DB password in Key Vault; B1ms PostgreSQL, Container Apps scale to zero | Accepted |
| D-017 | [Shared Result shape](D-017-shared-result-shape.md) | Expected failures return `Shared.Outcomes.Result<TValue, TError>`; endpoints map `TError` to ProblemDetails | Accepted |
| D-018 | [Staging database region](D-018-staging-database-region.md) | South Africa North has no small PostgreSQL capacity; staging database in North Europe, apps stay in SA | Accepted |
| D-019 | [Staging migrations](D-019-staging-migrations.md) | The API applies EF migrations at startup behind `Database:MigrateOnStartup` (staging only, one instance) | Accepted |
| D-020 | [Data protection keys](D-020-data-protection-keys.md) | Sign-in cookie keys stored in PostgreSQL so sign-ins survive scale-to-zero | Accepted |
| D-021 | [Local migrations](D-021-local-migrations.md) | `Database:MigrateOnStartup` also on in Development, so local runs create the schema | Accepted |
| D-022 | [Field-level error codes](D-022-field-error-codes.md) | 400s carry machine codes in a `fieldCodes` extension, never inside message text | Accepted |
| D-023 | [Quest storage](D-023-quest-storage.md) | A Quest is one row with filter columns plus the whole Quest as versioned `jsonb` | Accepted |
| D-024 | [AI cost limits](D-024-ai-cost-limits.md) | 5 Quest requests per child per day and a monthly US$ cap from `AiCallLog` | Accepted |
| D-025 | [Quest library sharing](D-025-quest-library-sharing.md) | The library reuses only approved Quests made from picked interests, never free text | Accepted |
| D-026 | [Library age band](D-026-library-age-band.md) | One library pool for all children aged 9–12 | Accepted |
| D-027 | [Coach questions in the Quest](D-027-coach-questions-in-quest.md) | The generator writes one coach question per mission; no separate coach call | Accepted |
| D-028 | [Evidence uploads](D-028-evidence-uploads.md) | Direct-to-Blob uploads with short-lived SAS; Finish needs a photo or voice note | Accepted |
| D-029 | [Skill levels and badges](D-029-skill-levels-and-badges.md) | One level per pillar from parent-confirmed missions; badges derived by rules, not stored | Accepted |
| D-030 | [Usage events and request limits](D-030-usage-and-limits.md) | Usage events table + logs; 10 requests per family per day; IP rate limits; upload sweeper and file checks | Accepted |
| D-031 | [Family export and delete](D-031-family-export-and-delete.md) | Delete is immediate (password + DELETE) and removes everything incl. library originals; only anonymous AI cost rows stay; export is one ZIP | Accepted |
| D-032 | [Adult session recheck](D-032-adult-session-recheck.md) | How often a parent's sign-in cookie is rechecked, so a deleted or signed-out session stops working on other devices: every 1 minute | Accepted |
| D-033 | [Production environment](D-033-production-environment.md) | Second environment from the same Bicep, deployed from `main` after Ntsika approves each release | Accepted |
| D-034 | [Seeded library Quests](D-034-seeded-library-quests.md) | A system library family owns Quests seeded from `backend/library-seed/`; Ntsika committing a file approves the original, each family's copy still needs its parent | Proposed |
