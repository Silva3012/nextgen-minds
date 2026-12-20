# D-033 — Production environment for the pilot

**Status:** Accepted · **Date:** 2026-12-20 · **Raised by:** Orchestrator · **Raised in:** M5 plan (S5.3)
**Context:** Real families need an environment that changes only when Ntsika releases, separate from staging (which redeploys on every merge to `develop` and holds test data).
**Options:** (a) a second environment from the same Bicep, deployed from `main` with a GitHub environment approval; (b) run the pilot on staging.
**Decision:** (a) — Ntsika, M5 plan card, 2026-12-18 ("Go as planned", ~US$16–20/month more).
- Same Bicep with an `environmentName` parameter; staging names unchanged.
- Own resource group `rg-nextgenminds-production`, Key Vault, database, storage, Container Apps, Log Analytics and Application Insights; own GitHub OIDC identity scoped to that resource group and the `production` GitHub environment.
- `deploy-production.yml` runs on push to `main`; the `production` GitHub environment has Ntsika as required reviewer, so every release waits for approval.
- Database region: South Africa North first (POPIA: child data in South Africa); North Europe only if SA North has no capacity, as for staging (D-018) — and then flagged for the lawyer review.
**Consequences:** Ntsika runs the setup script once with `production`, adds the secrets and the Anthropic key, and creates the GitHub environment with a required reviewer. Releases are PRs from `develop` to `main`.

[All decisions](README.md)
