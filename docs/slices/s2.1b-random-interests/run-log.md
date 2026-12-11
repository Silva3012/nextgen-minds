# Run log — S2.1b Random interest picks

Append-only, newest at the bottom.

---

## 2026-12-11 — slice started
Ntsika asked whether the 8 interests drift from the aim (they don't: the validator forces all four pillars) and asked to randomize them; chose "Bigger list, random 8, shuffle". Branched from `develop` (S2.2 PR #24 open in parallel).

## 2026-12-11 — backend (done by the Orchestrator; small change)
- `QuestInterests` grows to 24 (key + display word) with `All`; new `InterestOption` record; `GET /quest-requests/interests` (Child) → `[{key, label}]`.
- Tests: unit "every pickable interest passes the blocked-term screen"; integration list for a child (24, key + label) and adult 401. QuestRequestEndpointTests 26 passed; build 0 warnings; format clean.

## 2026-12-11 — frontend handoff (done)
- List loaded from `GET /quest-requests/interests` (TanStack Query; the child-session cookie isn't forwarded by server fetches today). Random draw in a lazy `useState` initialiser of `InterestChooser`, which mounts only after data arrives, so no hydration mismatch.
- `pickVisible` (picked first, then unseen, then the rest; no duplicates) and `surpriseMe` (2 distinct) with an injected random source; 16 Vitest cases. "Show me others" and "Surprise me" buttons (44 px), surprise announced in the live region.
- e2e specs pick the first chip instead of "Music".

## 2026-12-11 — moved into PR #24
Ntsika: "You can push to the same open PR". Merged this branch into `feature/s2.2-review-quest`; resolved the API client conflict by regenerating it from the running API, and the docs by hand. The S2.2 project spec now picks the first chip too, and the smoke test reads the chip's label for the header check. Vitest 103, lint, typecheck, format, build clean.

## 2026-12-11 — review: CHANGES REQUESTED → fixed
- Blocker: hand-written `Interest` type → now `components["schemas"]["InterestOption"]`. Also scoped the chips in a `role="group"` named "Interests" and pointed the e2e specs at it. Vitest 103, e2e 3 passed, lint/typecheck/format/build clean.
- Recorded in the write-up: child-photo risk from sport/dance/fashion interests (prompt tweak + eval cases suggested to Ntsika), 401 on the list shows "Try again".
- Write-up added; pushing to PR #24.
