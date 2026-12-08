# D-018 — Staging database region

**Status:** Accepted · **Date:** 2026-12-08 · **Raised by:** Orchestrator · **Raised in:** S0.1b (first staging deploy) · **Amends:** D-016 (database region only)
**Context:** Creating the PostgreSQL Flexible Server in South Africa North failed every time on 2026-12-08:
`RegionalAllocationFailed` for Standard_B1ms with no zone, and in zones 1, 2 and 3; `SkuNotAvailable` for Standard_B1s.
Staging cannot come up until the database exists.
**Options:**
- (a) Database in North Europe, everything else stays in South Africa North. Same cost. Each database round trip adds roughly 0.15–0.2 s. Staging holds test data only.
- (b) Move all of staging to North Europe. Same cost; app and database side by side; pages slower from South Africa; the South Africa pieces already created must be removed first.
- (c) Wait and retry South Africa North later. No cost, staging blocked for an unknown time.
- (d) General Purpose size in South Africa North. Stays in SA, about R2,000+ a month.
**Recommendation:** (a). It gets staging up now at the approved cost with the smallest change. Production's region (and POPIA data residency for real child data) is a separate decision before launch.
**Decision:** Accepted by Ntsika on 2026-12-08: option (a), database in North Europe, apps stay in South Africa North.
**Consequences:** `infra/main.bicep` takes `postgresLocation`; the deploy workflow sets it to `northeurope`. The firewall rule
(Azure services) already allows cross-region Azure traffic. Revisit when South Africa North has capacity, or for production.

[All decisions](README.md)
