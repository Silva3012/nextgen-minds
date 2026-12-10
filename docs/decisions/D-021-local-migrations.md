# D-021 — Local development migrates on start

**Status:** Accepted · **Date:** 2026-12-10 · **Raised by:** Orchestrator · **Raised in:** S1.1
**Context:** [D-019](D-019-staging-migrations.md) turned on `Database:MigrateOnStartup` only in staging, so a local run needed a manual `dotnet ef database update` first. Ntsika ran S1.1 locally without it, and sign-up failed with `relation "families.Adults" does not exist`.
**Options:**
- a) Also turn the switch on in `appsettings.Development.json`, so a local `dotnet run` creates and updates the schema by itself.
- b) Keep it off and document the manual step. One less automatic action, but easy to forget after every new migration.
**Recommendation:** a). Local runs use one API instance against a throwaway Docker database, so D-019's one-instance condition holds.
**Decision:** a) (Ntsika, 2026-12-10).
**Consequences:** `dotnet ef database update` becomes optional locally. `WebApplicationFactory` tests run as Development, so tests that must not migrate (the health tests, which use unreachable or empty databases) and the CI `api-client` job (no database) set `Database:MigrateOnStartup=false` explicitly. Production still has the switch off. D-019 stands for staging.

[All decisions](README.md)
