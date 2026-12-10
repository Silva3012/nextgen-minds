# Run log — S1.4 Parent resets a child's PIN

Append-only, newest at the bottom.

---

## 2026-12-10 16:30 — slice started
After M1, Ntsika asked to do the follow-ups first ("We can go with your suggestions first"). S1.4 and S1.5 added to `IMPLEMENTATION_PLAN.md`. Playwright timing asked on a card; privacy notice stays S5.2.

## 2026-12-10 16:40 — backend handoff
`PUT /children/{id}/pin` (Adult policy) → 204 | 400 (fieldCodes) | 401 | 403 | 404 `child_not_found`. `ChildrenService.SetPinAsync` hashes and, in one `ExecuteUpdate`, sets the hash and clears the lockout (the parent's reset wins over an in-flight login). PIN rules reused from `ChildValidator`. 418 unit + 111 integration green.
Found (out of scope, app-wide): a wrong JSON type in a body (e.g. `{"pin": 2486}`) returns 500, not 400. Suggested as a separate `fix/` branch.
