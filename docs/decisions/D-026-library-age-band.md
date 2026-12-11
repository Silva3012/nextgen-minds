# D-026 — Library age band

**Status:** Accepted · **Date:** 2026-12-11 · **Raised by:** Orchestrator · **Raised in:** S2.4
**Context:** D-025 says the library matches on "same age band". Children are stored as 9-10 or 11-12, but every Quest is generated and validated for one band, "9-12".
**Options:**
- a) One pool: any child aged 9–12 can reuse any approved Quest.
- b) Separate 9-10 and 11-12 pools (the generator and validator learn both bands first).
- c) One pool now, and store the child's band on each Quest so the pools can be split later.
**Recommendation:** c).
**Decision:** a) (Ntsika, decision card, 2026-12-11).
**Consequences:** S2.4 matches on the Quest's `AgeBand` column, which is always "9-12" today, so every approved Quest is in one pool. Splitting the pools later needs the generator to write band-specific Quests first.

[All decisions](README.md)
