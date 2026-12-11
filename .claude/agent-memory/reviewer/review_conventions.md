---
name: review-conventions
description: Non-obvious review conventions for NextGen Minds slices (write-up timing, test environment, catch-all at worker boundary)
metadata:
  type: project
---

- The slice write-up (`writeup.md`) is written by the Orchestrator AFTER Reviewer APPROVE (ORCHESTRATION.md step 7), so its absence at review time is not blocking.
- Integration tests use WebApplicationFactory's default environment = Development, so Development-only settings (Ai:Provider=Fake, Database:MigrateOnStartup=true) apply in tests unless overridden.
- S2.1 precedent (2026-12-11): a `catch (Exception)` at a BackgroundService job boundary (log ids only, mark the job Failed, keep the loop alive) was accepted as the worker equivalent of the global exception handler. Expect the same shape in later workers.
- Quest validator only accepts ageBand "9-12" (SchemaStructureRule); child bands (9-10, 11-12) live in Families. Watch S2.4 matching (D-025).

**Why:** learned while reviewing S2.1. **How to apply:** don't flag these as defects; do flag deviations from them.
