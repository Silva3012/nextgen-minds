# D-027 — Coach questions are written with the Quest

**Status:** Accepted · **Date:** 2026-12-14 · **Raised by:** Orchestrator · **Raised in:** M3 plan (S3.3)
**Context:** The plan had S3.3 make one Socratic coach question per mission with a separate AI call (`prompts/coach/v1.md`) the first time a mission opens. That text would reach a child without the safety review or a parent's approval, and it costs a call per mission.
**Options:**
- a) The Quest generator writes one coach question per mission (prompt v3 + schema field). It goes through validation, the safety review and parent approval with the rest of the Quest. No extra calls. Older Quests (and library copies of them) fall back to a fixed question per pillar.
- b) A separate coach call per mission on first open, checked by code only, as first planned.
**Recommendation:** a).
**Decision:** a) (Ntsika, M3 plan decision card, 2026-12-14).
**Consequences:** S3.3 changes the generator prompt (v3) and the Quest schema (new optional/required `coachQuestion` per mission, schema version bump with a reader for the old one), adds validator rules for it, and needs one eval run by Ntsika (~US$0.10). No `ICoach` interface or `prompts/coach/` is built. Approved Azure.Storage.Blobs for S3.2 in the same card.

[All decisions](README.md)
