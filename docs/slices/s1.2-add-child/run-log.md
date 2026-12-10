# Run log — S1.2 Parent adds a child

Append-only, newest at the bottom.

---

## 2026-12-10 14:35 — slice started
S1.1 merged (PR #17). Brief written. Orchestrator choices within the approved plan: age bands `9-10` / `11-12`, six fixed colour avatars (child's initial, no pictures), 4-digit PIN with an easy-PIN rule, at most 6 children per family. These are in the brief and the write-up so Ntsika can change them.

## 2026-12-10 14:45 — backend handoff
`Child` (`families.Children`, tenant-filtered), migration `AddChildren`, `ChildrenService`, `ChildValidator`, `Adult` policy, `GET/POST /children`. 404 unit + 61 integration tests green (one shared Testcontainers fixture for the new tests). Easy PIN arrives as `errors.pin[0]` starting `pin_too_easy: `. Avatar/age band are strings validated server-side. Seventh-child race not prevented (count check only).

## 2026-12-10 15:00 — frontend handoff
`/parent` shows "My children" (client query with loading/empty/error) and an add-child side panel: name, avatar and age band as radio groups, PIN + confirm (password inputs, numeric keypad). Error mapping for `child_name_taken`, `child_limit_reached`, `pin_too_easy`. Lint/typecheck/36 tests/format/build green. Live Playwright at 390 px and 1280 px: two children added and listed, duplicate name, easy PIN and PIN mismatch messages; avatar radios 48×48, age band 96×44, button 130×52.
