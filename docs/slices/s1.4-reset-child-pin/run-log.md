# Run log — S1.4 Parent resets a child's PIN

Append-only, newest at the bottom.

---

## 2026-12-10 16:30 — slice started
After M1, Ntsika asked to do the follow-ups first ("We can go with your suggestions first"). S1.4 and S1.5 added to `IMPLEMENTATION_PLAN.md`. Playwright timing asked on a card; privacy notice stays S5.2.

## 2026-12-10 16:40 — backend handoff
`PUT /children/{id}/pin` (Adult policy) → 204 | 400 (fieldCodes) | 401 | 403 | 404 `child_not_found`. `ChildrenService.SetPinAsync` hashes and, in one `ExecuteUpdate`, sets the hash and clears the lockout (the parent's reset wins over an in-flight login). PIN rules reused from `ChildValidator`. 418 unit + 111 integration green.
Found (out of scope, app-wide): a wrong JSON type in a body (e.g. `{"pin": 2486}`) returns 500, not 400. Suggested as a separate `fix/` branch.

## 2026-12-10 16:50 — frontend handoff
"New PIN" per child in `ChildList` opens `SetPinForm` (PIN + confirm; one open at a time); success shows "{Name}'s new PIN is saved." PIN checks and error mapping shared with the add-child form. Live at 390 px: easy PIN, mismatch, save, old PIN refused, new PIN logs in. Targets ≥ 44 px. All frontend checks green.

## 2026-12-10 17:00 — QA report: PASS
All criteria covered by `ChildPinResetTests` and live at 390 px: locked child reset and logs in at once, one form open at a time, child session → 403. No tests added (coverage complete). 418 unit + 111 integration; frontend checks green.

## 2026-12-10 17:10 — review verdict: CHANGES REQUESTED (1 blocking) and fix
Blocking: S1.3's login rehash (`SuccessRehashNeeded`) wrote `PinHash` by id only, so a parent's reset landing between the attempt's read and that write could be overwritten with the old PIN. Fixed by the orchestrator: the rehash is now compare-and-swap (`PinHash == checked hash`). Child-session and PIN-reset integration tests (47) green. Tenancy (the filter applies to `ExecuteUpdate`), lockout interaction, logging, validator reuse and frontend confirmed sound.

## 2026-12-10 17:15 — re-review: APPROVE
Compare-and-swap confirmed correct (compares the hash the attempt verified; parameterised; tenant filter applies). Non-blocking: no deterministic race test (noted in the write-up).

PR: https://github.com/Silva3012/nextgen-minds/pull/20
