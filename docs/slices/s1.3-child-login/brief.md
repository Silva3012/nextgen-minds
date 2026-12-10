# Brief — S1.3 Child logs in with a PIN

| | |
| --- | --- |
| Branch | `feature/s1.3-child-login` |
| Milestone | M1 |
| Depends on | S1.2 (merged, PR #18) |
| Relevant decisions | [D-003](../../decisions/D-003-authentication.md), [D-017](../../decisions/D-017-shared-result-shape.md), [D-022](../../decisions/D-022-field-error-codes.md) |
| Design screens | `docs/design/screens/02-child-login.html` (login), `docs/design/screens/03-home.html` (header and greeting only, for the Home shell) |

**User story:** As a child, on a browser where my parent is signed in, I pick my avatar, type my PIN and land on my Home, so that I can start building without ever holding a real password.

## Acceptance criteria
- On a browser with a signed-in adult, `/login/child` shows the family's children as avatars ("Who's building today?"). The child picks one, types a 4-digit PIN on the PIN pad and lands on the child Home shell (`/`).
- No adult session in the browser → no child session can be created (401), and `/login/child` sends the visitor to `/signin`.
- 5 wrong PINs for a child → that child is locked for 10 minutes (423 `pin_locked`), even with the right PIN. A correct PIN resets the count. Other children are not affected.
- The child session is a separate short-lived cookie: 60 minutes, sliding, HttpOnly, `SameSite=Lax`, `Secure` outside Development. It only works together with an adult session of the same family.
- A child cannot call adult-only endpoints: while a child session is active, every `Adult`-policy endpoint (including `/children` and `/auth/me`) returns 403 with code `child_session_active`.
- To get back into the parent area while a child is logged in, the parent re-enters their password (`/signin`); a successful adult sign-in ends the child session. Adult sign-out also ends any child session.
- A child can log out from Home ("Switch" / log out), which returns to `/login/child`.
- Works at phone width (390 px) and laptop width; PIN pad buttons at least 44 px (design uses large keys).
- D-022: S1.2's easy-PIN error moves from the `pin_too_easy: ` message prefix to a `fieldCodes` extension on the ValidationProblem (`{ "pin": "pin_too_easy" }`) with a plain message; the frontend reads `fieldCodes`.

## Backend part
- **Child lockout fields** on `Child`: `FailedPinAttempts` (int), `PinLockedUntil` (DateTimeOffset?). Migration `AddChildPinLockout`; run `dotnet format backend` afterwards.
- **Child cookie scheme** `ChildSession` (cookie `ngm.child`): claims `ngm:child_id` and `ngm:family_id`. 60 min sliding. 401/403 instead of redirects. Data protection is shared with the adult cookie (D-020).
- **Policies** (`AuthPolicies`):
  - `Adult`: adult scheme authenticated with a family claim **and no valid child session** in the request (else 403 + `code: child_session_active`).
  - `Child`: both schemes authenticated and both family claims equal.
  - Add `AdultOrChild` only if an endpoint in this slice uses it; otherwise leave it for the first slice that needs it and say so in the handoff.
- **`ICurrentUser`**: add `ChildId`. `FamilyId` must be correct on Adult and Child endpoints (read from the authenticated adult principal; the Child policy guarantees the child's family matches). Make sure the tenant filter works on child endpoints.
- **Endpoints** (Families module, thin; service returns `Result<TValue,TError>`):
  - `POST /auth/child-session` `{ childId, pin }` — requires an authenticated adult cookie (not the `Adult` policy, so a child can be switched). Child must belong to the adult's family (else 404, same as unknown id). Checks lockout first, then the PIN via `IPasswordHasher<Child>`. Success → 200 `ChildSession` + `ngm.child` cookie, resets count. Wrong → 401 `code: wrong_pin` with `attemptsLeft`. Fifth wrong → 423 `code: pin_locked` with `lockedUntil`. Locked → 423 likewise.
  - `GET /auth/child-session` — `Child` policy → 200 `ChildSession` | 401.
  - `DELETE /auth/child-session` → 204, clears the child cookie (no policy needed).
  - `POST /auth/signin` success and `POST /auth/signout` also clear the child cookie.
  - `/auth/me` moves to the `Adult` policy.
- **D-022**: ValidationProblem carries `fieldCodes` for coded field errors; `pin_too_easy` becomes `fieldCodes.pin`; message is plain text. Make sure OpenAPI still generates sensible types (extension may be untyped; the frontend reads it with a type guard).
- Use `TimeProvider` for lockout times. Never log PINs or names.

## Contract
```
POST   /auth/child-session  { childId: uuid, pin: string }
  200 ChildSession + Set-Cookie ngm.child | 401 (no adult) | 401 Problem { code: "wrong_pin", attemptsLeft: int }
  | 404 Problem { code: "child_not_found" } | 423 Problem { code: "pin_locked", lockedUntil: date-time }
GET    /auth/child-session  200 ChildSession | 401
DELETE /auth/child-session  204
ChildSession { childId: uuid, displayName: string, avatar: string }
Adult-policy endpoints while a child session is active: 403 Problem { code: "child_session_active" }
ValidationProblem (400) may carry fieldCodes: { [field]: code }
```

## Frontend part
- Regenerate the client. Move easy-PIN handling to `fieldCodes`.
- New `features/child-session/` (components, hooks, api).
- `/login/child` (design screen 2): server-side: no adult → redirect `/signin`; active child session → redirect `/`. Shows "Who's building today?", the family's children as avatar buttons (`aria-pressed`), "{Name}, enter your secret PIN", 4 dots with an `aria-label` like "2 of 4 digits entered", a 3×4 PIN pad (1–9, 0, delete with `aria-label`), and "Let's go". Physical keyboard digits and Backspace also work. Wrong PIN: clear the dots and say "That PIN is not right. {n} tries left." Locked: "Too many tries. Take a break and try again in 10 minutes." Top nav: NextGen Minds and a "Parent area" link to `/parent`. The design's "Add child" tile links to `/parent` (where adding happens). No children yet → friendly empty state pointing a grown-up to `/parent`.
- **`/` (Home)**: if a child session is active, render the child Home shell (design 03, header + greeting only): top nav with NextGen Minds, "Home" (current), and the child's avatar + name with a "Log out" button; "Hi {Name}", "Ready to build something today?", and an empty state "Your first project is coming soon." No fake project data, no "New project"/"My projects" links yet (S2/S4). Otherwise keep today's public landing.
- **Parent area while a child is logged in**: `getCurrentAdult` gets 403 `child_session_active` → the `(parent)` layout shows a "Grown-ups only" screen with a password form (email + password, reusing sign-in) that signs the adult in again (which ends the child session), then shows `/parent`. Sign out still works.
- Child-facing copy: short sentences, plain words, for a 9–12-year-old.
- Vitest for the PIN pad state logic (digits, delete, max 4, reset) and error mapping.

## Tests
- Integration: child session only with an adult cookie; wrong family's child → 404; wrong PIN → 401 with attemptsLeft 4..1; fifth → 423; locked even with right PIN; lock expires after 10 minutes (fake `TimeProvider`); correct PIN resets the count; other children unaffected; child cookie alone (adult cookie removed) → `GET /auth/child-session` 401; child session active → `/children` and `/auth/me` 403 `child_session_active`; adult sign-in clears child cookie; adult sign-out clears child cookie; DELETE ends it; cookie flags; `fieldCodes.pin == "pin_too_easy"`; nothing about PINs or names in logs.
- Live (QA, ad-hoc Playwright): full flow at 390 px: parent signs up, adds a child, goes to `/login/child`, child logs in, Home shows "Hi {Name}", `/parent` asks for the password, log out returns to the picker; lockout message after 5 tries.

## Out of scope
- Real Home content (current project, pillars), New project, My projects (S2.x, S4.x).
- Locking the device in "kid mode" between child sessions (see Notes).
- Forgotten PIN / changing a PIN (parent can't yet; later slice).

## Notes
- Known limitation to record in the write-up: when no child is logged in, the browser is in "adult mode" (the parent is signed in), so a child standing at the picker could open `/parent`. Closing that needs a "kid mode" device lock or a parent re-auth on every visit to the parent area; suggest it for later rather than build it now.
