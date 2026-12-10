# Run log — S1.5 Kid mode

Append-only, newest at the bottom.

---

## 2026-12-10 16:38 — slice started
Closes S1.3's known gap (a child could log out, then open the parent area). Design: a third signed cookie marks the browser as in kid mode; adult-only endpoints refuse it until the parent signs in with their password. Branch from `develop` while S1.4 (PR #20) waits for merge.

## 2026-12-10 — backend handoff (done)
- Third cookie scheme `KidMode` (`ngm.kidmode`): 14 days sliding, HttpOnly, Lax, Secure outside Development; claims family id + adult id (`AppClaimTypes.AdultId`).
- `POST /auth/kid-mode` (AdultCookie) → 204 + cookie | 401. Child login also sets it; sign-in success and sign-out clear it; wrong password and `DELETE /auth/child-session` leave it on.
- `NoKidModeRequirement`/`NoKidModeHandler` replace `NoChildSession*`; one decision point `KidModeCheck.GetStatusAsync`. 403 codes `child_session_active` (priority) or `kid_mode_on`; 401 with no adult.
- A marker for another family/adult is ignored (it can only take access away, never grants any).
- `GET /auth/child-session/choices` (AdultCookie) → `ChildChoice[] {childId, displayName, avatar}`, tenant-filtered, `/children` order.
- Tests: `KidModeEndpointTests` (16). 408 unit + 111 integration green; build 0 warnings; format clean.
- For frontend/QA: after a child logs out, `/auth/me` and `/children` return 403 until the parent signs in again.

## 2026-12-10 — frontend handoff (done)
- Regenerated `lib/api` from the running API. `toAdultLock` in `problems.ts` maps 403 `child_session_active`/`kid_mode_on` to a lock (Vitest cases).
- `AdultState` gains `kid-mode`; `(parent)` layout/page show the grown-ups gate for both locks, with kid-mode copy.
- `LetChildLogInButton` POSTs `/auth/kid-mode`, then opens `/login/child`; replaces the link in `ParentWelcome`.
- Picker reads `GET /auth/child-session/choices` (`useChildChoices`); `/login/child` renders in kid mode, redirects to `/` with a child session.
- No new packages. lint, typecheck, format, build clean; 57 Vitest tests pass. Manual Playwright: sign-up → button → picker → /parent gate → sign-in back to /parent. Child login/logout round trip not driven by hand (left to QA).

## 2026-12-10 — QA (PASS, round 1)
- Browser walk-through at 390px and 1280px (production build + API): button → picker → child login → gate (child copy) → logout → gate (kid-mode copy, API 403 `kid_mode_on`) → password sign-in clears kid mode. Direct /login/child + child login also locks. Wrong password keeps the lock. Targets 44–52px, no page errors.
- Suites: 408 unit + 111 integration, format clean; frontend lint/typecheck/build clean, Vitest green. No tests added (backend covered; e2e arrives in S1.6).
- Tip for S1.6: avatar radios are sr-only (`check({force:true})`); PIN 1234 is rejected as weak.

## 2026-12-10 — review round 1: CHANGES REQUESTED
- Major (FE): `router.push` leaves `/parent` in history; Back may show the cached parent page. Use replace + refresh and drop cached family queries.
- Major: S1.4 merged; rebase done (`-X theirs`, docs repaired). Add a test that `PUT /children/{id}/pin` answers 403 `kid_mode_on`.
- Minors taken: marker lifetime longer than the adult cookie and not sliding; shared adult-identity helper; `TurnOnAsync` returns a `Result`; unit test for same-family/other-adult marker; nit comment on the unreachable `Off` branch.

## 2026-12-10 — review fixes (round 1)
- Backend: PUT pin locked test; marker 400 days, non-sliding; scheme-registration warning; shared `FindAdultIdentity()`; `TurnOnAsync` returns `Result`; `KidModeCheckTests` (5, incl. same family/other adult → Off); `Off` falls through to the default handler. 423 unit + 128 integration green, format clean.
- Frontend: `router.replace` + `refresh` on kid mode, child login/logout and sign-out; `queryClient.clear()` on kid mode, sign-out and child logout. Hand check (prod build): Back never shows the children list or New PIN form. 61 Vitest tests; lint, typecheck, build, prettier green.

## 2026-12-10 — review round 2: APPROVE
- All round-1 findings resolved. Non-blocking taken: child login also clears the query cache; run log put in time order. Noted in the write-up: marker lapse after 400 days; switch on `KidModeFailure` if it grows.
- Write-up added. PR next.
