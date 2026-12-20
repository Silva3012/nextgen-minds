# S5.3 — Launch readiness

| | |
| --- | --- |
| Milestone | M5 — Harden and launch the pilot |
| Branch / PR | `feature/s5.3-launch-readiness` / #39 |
| User story | As Ntsika, I can release the pilot to real families on a production environment that only changes when I approve a release, with a library that already has good Quests in it, and one test that proves the whole journey still works. |
| Relevant decisions | [D-016](../../decisions/D-016-staging-hosting.md), [D-018](../../decisions/D-018-staging-database-region.md), [D-025](../../decisions/README.md), [D-033](../../decisions/D-033-production-environment.md), [D-034](../../decisions/D-034-seeded-library-quests.md) (Proposed) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S5.1, S5.2 |

## What was built

- **User-visible (Ntsika):** a production environment that deploys from `main` only after Ntsika approves each release; a way to pre-load the Quest library from files Ntsika picks; a command to export pilot ratings into the eval set. Families see no new screen.
- **Infra:** one Bicep for both environments (`environmentName` = `staging` | `production`), per-environment settings, `deploy-production.yml`, and both setup scripts taking the environment. `infra/README.md` has the production steps, costs and rollback.
- **Backend:** library seed loader (`Modules/Quests/Library/Seed/`) run at startup by a background worker behind `LibrarySeed:Enabled`; a system library owner in Families (`ILibraryOwner`); the eval runner now also writes `quests/<id>.json` in seed format; new `export-ratings` command in the evals runner.
- **Frontend:** no app changes. One Playwright test, `frontend/e2e/full-journey.spec.ts`.
- **Tests:** 962 unit, 458 integration (seed checker, id pinning, seeder idempotency and tenancy, owner can't sign in, ratings export screening and SQL), 22 Playwright tests including the full journey.

## Why

M5's goal is a pilot with real families. Staging redeploys on every merge and holds test data, so real families need an environment that only changes on Ntsika's say-so (D-033). An empty library on day one means every child's first request costs an AI call and waits ~40 s; seeding a few eval-checked Quests fixes that. Pilot ratings are the best eval data we'll get, so they need a safe way back into `backend/evals/`. The full-journey test is the launch checklist in code: if it passes, the pilot path works.

## How it works

### Production environment

- `infra/main.bicep` builds every name as `<prefix>-ngm-${environmentName}`; the default is `staging`, so staging names are byte-for-byte unchanged (checked by diff and by the reviewer). Production gets AI cap US$10, API `minReplicas: 1` (no cold start for families), web 0, Log Analytics cap 0.25 GB/day, 7-day backups, `ASPNETCORE_ENVIRONMENT=Production`.
- `deploy-production.yml`: on push to `main` (or manual run), builds images tagged with the commit SHA (web gets a `-production` suffix because the API address is baked in), then the `deploy` job runs in the `production` GitHub environment, so it waits for Ntsika's approval. Concurrency never cancels a running deploy. The database tries South Africa North; manual-run inputs allow North Europe if Azure has no capacity (as D-018). Later runs keep the existing database's region, size and zone.
- Setup scripts create a separate resource group, Key Vault, identity (scoped to that resource group and the `production` GitHub environment) and print the environment-scoped secrets. The bash script refuses to run if an exported `RG`/`APP_NAME`/`GH_ENV` doesn't name the chosen environment, so a production run can't hit staging.

### Library seed

```mermaid
sequenceDiagram
  participant W as LibrarySeedWorker
  participant S as QuestLibrarySeeder
  participant C as LibrarySeedChecker
  participant DB as quests.*
  W->>S: on startup (3 retries)
  S->>S: read backend/library-seed/*.json
  S->>C: Check(file)
  C-->>S: refused (log, skip) or SeedCandidate(ids, Quest)
  S->>DB: exists? (filter bypass, id only)
  S->>DB: insert Approved Quest owned by the library family
```

- Each file holds the Quest JSON as generated (schema v2) plus the request facts the library matches on. `LibrarySeedChecker` runs the same `IQuestValidator` (schema + every `IQuestRule`), `RequestFidelityCheck` and `QuestRequestValidator` as a generated Quest. A bad file is logged and skipped; startup never fails.
- Ids are a SHA-256 of the file's own `quest` JSON in compact form, so whitespace or a `source` note don't matter, and neither does a later change to the Quest record. A unit test pins the ids.
- Owner: a system library family (`5e1f0000-…-0001`) with no adult and no child row, so nobody can sign in as it. The tenant filter hides its rows from every family; only `QuestLibrary`'s deliberate cross-family match returns them. Family export and delete filter on the caller's family, so they never touch seed rows.
- Eval runner writes `quests/<id>.json` only for Quests that passed the whole pipeline, including the safety review. Ntsika copies the ones they like into `backend/library-seed/`.

### Ratings export

`export-ratings --connection …` reads ratings joined to Quest titles in a read-only transaction with constant SQL, never reads family/adult/child ids, reduces dates to the day, withholds whole comments that look like an email, link or phone number, and guards cells against spreadsheet formulas. Output is gitignored.

### Key files

| File | Role |
| --- | --- |
| `infra/main.bicep`, `infra/modules/apps.bicep` | environment parameter and per-environment settings |
| `.github/workflows/deploy-production.yml` | production release with approval gate |
| `infra/setup-azure.sh` / `.ps1` | one-time Azure setup per environment |
| `Modules/Quests/Library/Seed/QuestLibrarySeeder.cs` | loads and stores seed files |
| `Modules/Quests/Library/Seed/LibrarySeedChecker.cs` | same bar as generated Quests; seed ids |
| `Modules/Families/LibraryOwner.cs` | the system library family |
| `backend/library-seed/README.md` | how Ntsika adds a seed |
| `backend/evals/NextGenMinds.Evals/ExportRatingsCommand.cs` | ratings export |
| `frontend/e2e/full-journey.spec.ts` | launch-checklist test |

### Domain and safety rules enforced

- **Rule 4:** seeds pass schema → rules → fidelity at load; the safety review is the eval run; Ntsika committing the file is the adult approval of the library original; each family's copy is a Draft its own parent approves (D-034, `LibrarySeedTests`).
- **Rule 1–2:** the full-journey test completes all four pillars plus Show and needs parent confirmation for the stamp.
- **Rule 5:** the seed owner has no credentials; the e2e test shows a child session only after a parent sign-in.
- **Rule 6 / POPIA:** ratings export reads no child data; production database tries South Africa first.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Same Bicep with a parameter | Separate production templates | No drift between environments | Every infra change now affects both; staging deploys first |
| API `minReplicas: 1` in production | Scale to zero like staging | Families don't wait 10–20 s on a cold start | ~US$5–6/month; drop to 0 if the pilot is quiet |
| Seed at startup from files | Admin upload screen; SQL script | Reviewed in a PR, no new UI, idempotent | Retiring a seed is manual (D-034) |
| System library family | Nullable FamilyId on Quests | Keeps the tenant filter simple and strict | One fixed-id family to remember in reports |
| Rollback by re-running the deploy job | Image SHA input on the workflow | Less to build now | Only works for runs under 30 days; then a revert PR |

## Known limitations and follow-ups

- `backend/library-seed/` ships empty: Ntsika re-runs the eval and picks Quests (card answer "re-run eval, you pick").
- D-034 is Proposed until Ntsika accepts it.
- The PowerShell setup script was not parsed here (no pwsh in the cloud container); it mirrors the bash one.
- Ratings CSV can carry a Quest title that echoes a child's "something I noticed" text: it stays on Ntsika's machine (evals README).
- Staging gets two new env vars on its next deploy (one new revision, no renames).
- Still open from the plan: custom domain/TLS, alerting, privacy notice text and lawyer review (Ntsika), `fix/quests-missions-boundary`.

## How to try it

- **Full journey locally:** `docker compose up -d`, then `cd frontend && npm run e2e -- full-journey`.
- **Seed:** put a `quests/<id>.json` from an eval report into `backend/library-seed/`, start the API with `LibrarySeed__Enabled=true`, look for "1 added" in the log; a child whose picks match is offered it.
- **Production:** follow "Production" in `infra/README.md`.
