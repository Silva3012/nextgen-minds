# D-024 — AI cost limits

**Status:** Accepted · **Date:** 2026-12-11 · **Raised by:** Orchestrator · **Raised in:** M2 plan (S2.1)
**Context:** From M2, a child's request triggers paid model calls on a public staging site. Ntsika has a limited API budget. A full eval run cost about US$0.09 for 20 Quests.
**Options:**
- a) A per-child daily limit (5 Quest requests a day; a regenerate counts as a request) plus a configurable monthly cap in US dollars, worked out from `AiCallLog`. When the cap is reached, new requests are refused with a friendly message until the next month.
- b) Log costs only, no limits.
**Recommendation:** a). It bounds spend without blocking normal use; both numbers live in configuration.
**Decision:** a) (Ntsika, M2 plan decision card, 2026-12-11).
**Consequences:** S2.1 persists every AI call in `AiCallLog` (rule 8) and checks both limits before queuing a request. Defaults: `QuestLimits:RequestsPerChildPerDay = 5`, `QuestLimits:MonthlyCostCapUsd` set per environment (staging: 5). Days and months are UTC.

[All decisions](README.md)
