# D-019 — Database migrations on staging

**Status:** Accepted · **Date:** 2026-12-09 · **Raised by:** Orchestrator · **Raised in:** S1.1
**Context:** S1.1 adds the first EF Core migrations. Staging needs them applied on every deploy, and GitHub's runners cannot reach the staging database (it only allows Azure services).
**Options:**
- a) The API applies pending migrations when it starts, behind a config switch (`Database:MigrateOnStartup`), on only in `appsettings.Staging.json`. Simple; no network change. Only safe with one instance (two instances starting at once could race).
- b) An EF migration bundle run from the deploy workflow. Safe with many instances; needs the database firewall opened to GitHub runners or a job inside Azure.
**Recommendation:** a). Staging runs `maxReplicas: 1` (D-016), so the race cannot happen. Revisit before production or before raising `maxReplicas`.
**Decision:** a) (Ntsika, 2026-12-09, with the M1 plan).
**Consequences:** Startup fails loudly if a migration fails. Local development and tests apply migrations explicitly; the switch stays off by default.

[All decisions](README.md)
