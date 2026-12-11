# Run log — S2.1b Random interest picks

Append-only, newest at the bottom.

---

## 2026-12-11 — slice started
Ntsika asked whether the 8 interests drift from the aim (they don't: the validator forces all four pillars) and asked to randomize them; chose "Bigger list, random 8, shuffle". Branched from `develop` (S2.2 PR #24 open in parallel).

## 2026-12-11 — backend (done by the Orchestrator; small change)
- `QuestInterests` grows to 24 (key + display word) with `All`; new `InterestOption` record; `GET /quest-requests/interests` (Child) → `[{key, label}]`.
- Tests: unit "every pickable interest passes the blocked-term screen"; integration list for a child (24, key + label) and adult 401. QuestRequestEndpointTests 26 passed; build 0 warnings; format clean.
