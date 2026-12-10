# Run log — S1.5 Kid mode

Append-only, newest at the bottom.

---

## 2026-12-10 17:30 — slice started
Closes S1.3's known gap (a child could log out, then open the parent area). Design: a third signed cookie marks the browser as in kid mode; adult-only endpoints refuse it until the parent signs in with their password. Branch from `develop` while S1.4 (PR #20) waits for merge.

## 2026-12-10 — backend handoff (done)
- Third cookie scheme `KidMode` (`ngm.kidmode`): 14 days sliding, HttpOnly, Lax, Secure outside Development; claims family id + adult id (`AppClaimTypes.AdultId`).
- `POST /auth/kid-mode` (AdultCookie) → 204 + cookie | 401. Child login also sets it; sign-in success and sign-out clear it; wrong password and `DELETE /auth/child-session` leave it on.
- `NoKidModeRequirement`/`NoKidModeHandler` replace `NoChildSession*`; one decision point `KidModeCheck.GetStatusAsync`. 403 codes `child_session_active` (priority) or `kid_mode_on`; 401 with no adult.
- A marker for another family/adult is ignored (it can only take access away, never grants any).
- `GET /auth/child-session/choices` (AdultCookie) → `ChildChoice[] {childId, displayName, avatar}`, tenant-filtered, `/children` order.
- Tests: `KidModeEndpointTests` (16). 408 unit + 111 integration green; build 0 warnings; format clean.
- For frontend/QA: after a child logs out, `/auth/me` and `/children` return 403 until the parent signs in again.
