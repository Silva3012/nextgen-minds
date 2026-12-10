# Run log — S1.3 Child logs in with a PIN

Append-only, newest at the bottom.

---

## 2026-12-10 15:15 — slice started
S1.2 merged (PR #18); D-022 accepted. Orchestrator choices within D-003 and the approved plan: child cookie 60 min sliding; adult-only endpoints refuse a request carrying a child session (403 `child_session_active`), and the parent re-enters their password to return to the parent area; child Home shell lives at `/` when a child session is active.

## 2026-12-10 15:35 — backend handoff
Child lockout fields + migration `AddChildPinLockout` (failed count incremented in SQL). `ChildSession` cookie scheme (`ngm.child`, 60 min sliding). Policies: `AdultCookie` (new: adult cookie only, used by `POST /auth/child-session` so a child can be switched), `Adult` (adds "no child session" → 403 `child_session_active`), `Child` (both cookies, same family). `AdultOrChild` not added (nothing uses it yet). `ICurrentUser.ChildId`; tenant filter proven on a Child endpoint. `POST/GET/DELETE /auth/child-session`; sign-in and sign-out clear the child cookie; `/auth/me` on `Adult`. D-022: `fieldCodes.pin = "pin_too_easy"` with a plain message. 407 unit + 90 integration green.
Contract: `POST /auth/child-session {childId, pin}` → 200 ChildSession | 401 (no adult) | 401 `{code: wrong_pin, attemptsLeft}` | 404 `child_not_found` | 423 `{code: pin_locked, lockedUntil}`; `GET` → 200 | 401; `DELETE` → 204. `ChildSession {childId, displayName, avatar}`.

## 2026-12-10 15:50 — frontend handoff
`features/child-session/` (PIN pad and dots, picker, login, child Home nav and shell, log out, grown-ups gate). `/login/child` (design 02), `/` moved to a `(home)` group: child Home shell (design 03 header and greeting) when a child is logged in, public landing otherwise. `(parent)` layout shows "Grown-ups only" (password) while a child session is active. Easy-PIN now read from `fieldCodes`. Lint/typecheck/50 tests/format/build green. Live at 390 px and 1280 px: full flow, wrong-PIN countdown 4→1 then the 10-minute message, PIN keys 92×56 px, no overflow.

## 2026-12-10 16:05 — QA report: PASS (one minor defect)
All criteria pass (tests and live at 390 px and 1280 px): countdown and lock, locked child refused with the right PIN, sibling unaffected, lock expiry (psql), 403 `child_session_active` from the child's browser, grown-ups gate, adult cookie removed ends the child's access, other family's child → 404, keyboard-only login. Added 3 tests (61 idle minutes → 401, sliding renewal, wrong PIN while locked doesn't extend the lock).
Defect 1 (frontend, minor): Enter on the focused avatar button re-selects it and clears the PIN instead of submitting. Routed to frontend with the review findings.

## 2026-12-10 16:15 — review verdict: CHANGES REQUESTED (1 blocking)
Blocking (backend): PIN lockout is not race-safe. The lock is read before the slow hash check and never re-checked, so parallel guesses get about N tries per lock window, and an in-flight correct PIN clears a lock set meanwhile. Fix: claim each attempt with one conditional update before hashing; conditional reset on success; parallel-guess test.
Routed in the same round: backend — default authorization policy refuses child sessions; `ChildId` only from the child-scheme identity; name the `Locked` case; validate the PIN format before hashing. Frontend — Enter submits the PIN (QA defect 1); stable PIN pad handlers; polite live region on the dots.
Two-cookie design, tenancy, cookies, enumeration, logging, migration, D-022 helper and frontend standards confirmed sound.

## 2026-12-10 16:40 — review fixes (round 1)
Backend: lockout claims each attempt in a short `SELECT … FOR UPDATE` transaction before hashing (locked or 5 used → 423 without hashing); the fifth claim writes the lock; a correct PIN resets only when no lock is set; 20 parallel wrong PINs → at most 4 × 401, rest 423, right PIN then refused. Default authorization policy is now `Adult` (refuses child sessions). `ChildId` read only from the child-scheme identity. Malformed PIN counts as an attempt without hashing. 408 unit + 94 integration green.
Frontend: Enter submits with 4 digits even when an avatar has focus; `PinForm` split out (re-picking the same avatar keeps the PIN); stable keydown listener; dots announced politely through a hidden status. 54 Vitest tests; lint/typecheck/format/build green; live Enter check passed.

## 2026-12-10 16:55 — re-review: CHANGES REQUESTED (1 blocking, round 2 of max 3)
Race fix confirmed sound (row lock holds under EF's subquery; serialised claims; conditional resets). New blocking: if the fifth wrong request is cut off between the claim and the lock write, the row stays at count 5 with no lock, and the child is refused forever. Fix: heal that state inside the claim transaction (set the lock and reset the count), write the lock with `CancellationToken.None`, add a test. Also routed: Enter takeover skips the Delete key and links; `ChangeTracker.Clear()` on early returns.

## 2026-12-10 17:15 — final re-review: APPROVE
Round-2 blocker fixed (a cut-off fifth try now becomes a normal 10-minute lock; tested). Enter on the Delete key or a link keeps its own behaviour (orchestrator change). Non-blocking applied: the repaired lock is logged. Left: the test fixture's `SetPinStateAsync` builds SQL from a Guid and an int with interpolation (tests only, no injection risk). 408 unit + 95 integration, frontend 54 tests, all checks green.

PR: https://github.com/Silva3012/nextgen-minds/pull/19

## 2026-12-10 16:10 — follow-up from Ntsika
No way to reach `/login/child` from the parent area. Added a "Let a child log in" button next to "My children".
