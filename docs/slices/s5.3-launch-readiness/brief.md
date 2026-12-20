# Brief — S5.3 Launch readiness

| | |
| --- | --- |
| Branch | `feature/s5.3-launch-readiness` |
| Milestone | M5 — Harden and launch the pilot |
| Depends on | S5.1, S5.2 (merged) |
| Relevant decisions | [D-016](../../decisions/D-016-staging-hosting.md), [D-018](../../decisions/README.md) (DB region), [D-025](../../decisions/D-025-quest-library-sharing.md), D-033 (this slice) |
| New dependencies | none |

**User story:** As Ntsika, I can release the pilot to real families on a production environment that only changes when I approve a release, with a library that already has good Quests in it, and one test that proves the whole journey still works.

## Acceptance criteria
### 1. Production environment (infra + CI)
- `infra/main.bicep` (+ modules) takes an `environmentName` parameter (`staging` | `production`), used in every resource name and tag. **Staging resource names must come out exactly as today** (`log-ngm-staging`, `appi-ngm-staging`, `cae-ngm-staging`, `ca-ngm-api-staging`, `ca-ngm-web-staging`, `pg-ngm-staging-<hash>`, storage, etc.) — verify by building both and diffing names; a rename would recreate staging.
- Per-environment settings as parameters with staging defaults unchanged: monthly AI cap (`QuestLimits__MonthlyCostCapUsd`; production default e.g. 10 — confirm with what staging uses), min replicas (production API and web `minReplicas: 1`? — cost trade-off: scale-to-zero cold starts ~10–20 s vs ~US$? per month; recommend and explain, keep cheap), Log Analytics cap, DB backup retention (production 7 → keep 7 unless cheap to raise), `MigrateOnStartup` true (single instance, as D-021).
- `infra/setup-azure.sh` **and** `infra/setup-azure.ps1` take the environment (`staging` default, `production`): resource group `rg-nextgenminds-production`, Key Vault, generated DB password, app registration `gh-nextgenminds-production`, federated credentials for GitHub environment `production` (both subject formats, as staging), Contributor on that RG only. Re-runnable. Print the GitHub secrets to add to the **production** GitHub environment (environment-scoped secrets, so staging and production identities differ).
- `.github/workflows/deploy-production.yml`: on push to `main` and `workflow_dispatch`; job `environment: production` (Ntsika adds a required reviewer on that GitHub environment → manual approval per release); builds and pushes images tagged with the commit SHA (same images approach as staging; reuse via a reusable workflow or composite if it avoids duplication without making it hard to read — explain), deploys Bicep with `environmentName=production`, smoke test like staging. Concurrency group `deploy-production`, never cancel in progress.
- DB region: production tries **South Africa North** first (child data in South Africa, POPIA) with a documented fallback to North Europe (D-018) via the workflow inputs that staging already has. Add the same inputs.
- `infra/README.md`: a "Production" section — Ntsika's steps in order (create GitHub environment `production` with required reviewer = Silva3012 and branch rule `main`; run setup script with production; add the 3 secrets to the environment; add `anthropic-api-key` to the production Key Vault; open a PR develop → main; approve the deploy), costs, and how to roll back (re-run the deploy workflow for an older SHA).
### 2. Library seed
- A seed mechanism loads approved library Quests from JSON files committed in `backend/library-seed/*.json` (each: the Quest JSON exactly as generated (schema v2) + the request facts the library matches on: interests, sessions, minutesPerSession, ageBand). Runs at API startup behind config `LibrarySeed:Enabled` (true in staging/production, false in tests unless a test enables it), idempotent (a content hash or seed key stored, never inserts twice, never touches family data).
- Seeded Quests must pass the same `QuestValidator` + rules as generated ones (refuse and log a file that fails; never crash startup). They are owned by a dedicated system "library" owner that no person can sign in as and that never appears to families — design this with tenancy in mind (seeded rows are only ever read via the library's deliberate cross-family query). Explain the design; a new D-0xx if it changes D-025.
- Rule 4 (no Quest reaches a child without validation → rules → safety review → adult approval): seeded Quests were safety-reviewed in the eval run and are approved by Ntsika by committing them; record that in the write-up and in a `backend/library-seed/README.md`. A family copying a library Quest still needs its own parent's approval (unchanged).
- Eval runner: also write each produced Quest's JSON to `quests/<id>.json` in the report (plus its request facts), so Ntsika can copy chosen files into `backend/library-seed/`. **Folder ships empty (README only) until Ntsika picks** (decision card pending: re-run eval and pick / the 4 built-in samples / empty).
### 3. Ratings → eval export
- Evals runner command `export-ratings --connection <conn> [--out backend/evals/quest-set/ratings-pilot.csv]`: reads `quests.QuestRatings` joined to Quest titles (no family ids, no child names; comment text included — check D-031/POPIA: comments are adult text; strip anything that looks like contact details again), writes a CSV the existing `ratings` command can summarise, or a sibling format with a README note. Document how Ntsika runs it against production (temporary firewall rule for their IP, delete it after).
### 4. Full-journey Playwright test
- `frontend/e2e/full-journey.spec.ts`: parent signs up with consent → adds a child → child logs in with PIN → picks interests → Quest generated (fake provider) → sends to parent → parent approves → child does every mission with a photo (+ reflection on one) → parent confirms work on Check work → child sees levels/badges and Quest stamp on My projects → PDF downloads → parent rates the project → parent exports family data (ZIP downloads). Reuse helpers; this is the launch-checklist test.

## Out of scope
Custom domain and TLS certificates, alerting rules, autoscale beyond 1, blue/green deploys, backups beyond Azure defaults, the privacy notice text (Ntsika), the lawyer review (Ntsika).
