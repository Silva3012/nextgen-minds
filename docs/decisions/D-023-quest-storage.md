# D-023 — Quest storage

**Status:** Accepted · **Date:** 2026-12-11 · **Raised by:** Orchestrator · **Raised in:** M2 plan (S2.1)
**Context:** M2 stores generated Quests. A Quest is a nested document (missions, materials, show plan) whose shape is owned by the validator's schema (S0.2) and may change as prompts evolve.
**Options:**
- a) One `quests.Quests` row per Quest: queryable columns (id, family, child, request, status, age band, interests, created/approved times) plus the full Quest as a `jsonb` column with a `SchemaVersion` integer.
- b) Fully relational tables for missions, materials and steps.
**Recommendation:** a). The Quest is always read and written whole, the validator already defines its shape, and a schema version lets old Quests be read after the shape changes. Columns cover everything we filter on.
**Decision:** a) (Ntsika approved with the M2 plan, 2026-12-11).
**Consequences:** Reading a Quest deserialises the JSON with the version's parser. Searching inside missions needs `jsonb` queries (not needed in M2). A shape change bumps `SchemaVersion` and keeps a reader for older versions.

[All decisions](README.md)
