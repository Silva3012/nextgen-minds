# S1.3 — Child logs in with a PIN

| | |
| --- | --- |
| Milestone | M1 |
| Branch / PR | `feature/s1.3-child-login` / [#19](https://github.com/Silva3012/nextgen-minds/pull/19) |
| User story | As a child, on a browser where my parent is signed in, I pick my avatar, type my PIN and land on my Home, so that I can start building without ever holding a real password. |
| Relevant decisions | [D-003](../../decisions/D-003-authentication.md), [D-017](../../decisions/D-017-shared-result-shape.md), [D-020](../../decisions/D-020-data-protection-keys.md), [D-022](../../decisions/D-022-field-error-codes.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S1.2 |

## What was built

- **User-visible:**
  - On a browser where a parent is signed in, `/login/child` (design screen 2) asks "Who's building today?" and shows the family's children as avatars. The child picks theirs and types a 4-digit PIN on a big PIN pad. The keyboard works too: digits, Backspace and Enter.
  - A wrong PIN says how many tries are left. After 5 wrong PINs that child gets a 10-minute break.
  - The right PIN opens the child's Home at `/` (design screen 3, header and greeting only): "Hi {Name}" and "Your first project is coming soon." The child can log out, which returns to the picker.
  - The parent area has a "Let a child log in" button that opens the picker.
  - While a child is logged in, the parent area shows "Grown-ups only". The parent signs in again with their password, which ends the child's session.
- **Backend:**
  - Child sessions: `POST/GET/DELETE /auth/child-session`, plus a second cookie scheme `ChildSession` (cookie `ngm.child`).
  - PIN lockout fields on `Child`, added by migration `AddChildPinLockout`.
  - Three policies: `AdultCookie`, `Adult` and `Child`. The default policy is now `Adult`.
  - `ICurrentUser.ChildId`.
  - D-022: field error codes now go in a `fieldCodes` extension, so `pin_too_easy` moved there.
- **Frontend:**
  - `features/child-session/`: PIN pad logic, `PinPad`, `PinDots`, `PinForm`, `ChildPicker`, `ChildLogin`, child Home and nav, `LogOutButton` and `GrownUpsGate`.
  - Server helpers that tell signed-out, adult and child states apart.
  - Route groups: `(child)` holds `/login/child`. `(home)` holds `/`, which shows the child Home or the public landing page.
- **Tests:**
  - 30+ new integration tests on PostgreSQL. They cover: no child session without an adult; another family's child (404); the countdown and lock; lock expiry and reset with a fake clock; siblings unaffected; 20 parallel wrong PINs (at most 4 get through as wrong-PIN answers, the rest are refused as locked); recovery from a cut-off fifth try; 403 `child_session_active` on adult endpoints; the child cookie alone (401); sign-in and sign-out ending the child session; 60-minute idle expiry and sliding renewal; cookie flags; and no PINs or names in the logs.
  - A unit test proves the default policy refuses child sessions.
  - Vitest covers the PIN pad state, the Enter handling and the error messages.
  - QA ran the full flow live at 390 px and 1280 px.

## Why

This is the last slice of M1 and the core of domain rule 5: children never hold real credentials. A child gets a picture and a 4-digit PIN that only work on a browser where their own parent is signed in, and a session that ends on its own. M2's Quest flow is built on top of this child session.

## How it works

### Data flow

```mermaid
sequenceDiagram
  participant C as Child (browser with adult cookie)
  participant A as API /auth/child-session
  participant S as ChildSessionService
  participant DB as PostgreSQL
  C->>A: POST {childId, pin} (ngm.adult sent)
  A->>A: AdultCookie policy (adult signed in)
  A->>S: CreateAsync
  S->>DB: BEGIN; SELECT child FOR UPDATE (tenant filter); claim attempt; COMMIT
  alt locked or 5 tries used
    S-->>A: Locked (423, lockedUntil)
  else attempt claimed
    S->>S: check PIN hash (only if 4 digits)
    alt wrong
      S->>DB: 5th claim? write 10-minute lock
      S-->>A: WrongPin (401, attemptsLeft)
    else right
      S->>DB: reset count (only if no lock was set meanwhile)
      S-->>A: ChildSession + sign in ChildSession scheme
    end
  end
  A-->>C: response (+ Set-Cookie ngm.child)
```

- **Two cookies, three policies:**
  - `AdultCookie` asks only for a signed-in adult. `POST /auth/child-session` uses it, so one child can switch to another.
  - `Adult` also asks that no child session is present. Otherwise the `ChildAwareAuthorizationResultHandler` returns 403 `child_session_active`.
  - `Child` asks for both cookies, with the same family on each.
  - The default policy is `Adult`, so a future bare `RequireAuthorization()` cannot let a child through.
  - `HttpCurrentUser` reads the family from the adult identity and the child id only from the child-scheme identity, so the tenant filter works on child endpoints.
- **Lockout:** each attempt is claimed before the PIN is hashed, in a short transaction that locks the child's row (`SELECT … FOR UPDATE`). Parallel guesses are therefore counted one by one. If the request that used the fifth try is cut off before it writes the lock, the next try writes it, so a child can never be locked out for good.
- **Cookie:** `ngm.child` is HttpOnly, `SameSite=Lax` and `Secure` outside Development. It is a session cookie with a 60-minute sliding ticket. Adult sign-in, adult sign-out and `DELETE /auth/child-session` all clear it.
- **Frontend state:**
  - `getAdultState()` returns signed-out, adult or child-session.
  - `getChildSession()` makes no API call when there is no `ngm.child` cookie.
  - `/login/child` sends a visitor with no adult to `/signin`, and a logged-in child to `/`.
  - The `(parent)` layout shows the grown-ups gate when the adult state is child-session.

### Key files

| File | Role |
| --- | --- |
| `backend/src/NextGenMinds.Api/Modules/Families/ChildSessions/ChildSessionService.cs` | Claim, check, lock, reset |
| `backend/src/NextGenMinds.Api/Modules/Families/Authorization/` | Requirements, handlers, 403 result handler |
| `backend/src/NextGenMinds.Api/Modules/Families/AuthPolicies.cs`, `FamiliesModule.cs` | Policies, schemes, default policy |
| `backend/src/NextGenMinds.Api/Shared/Tenancy/HttpCurrentUser.cs` | Adult and child identities |
| `backend/src/NextGenMinds.Api/Shared/Http/ValidationProblems.cs` | `fieldCodes` (D-022) |
| `frontend/features/child-session/` | PIN pad, login, Home, gate, server helpers |
| `frontend/app/(child)/login/child/`, `frontend/app/(home)/` | Routes |

### Domain and safety rules enforced

- **Rule 5:**
  - A child gets a picture and a PIN, never a password.
  - A child session needs an adult session of the same family.
  - The session is short-lived (60 minutes idle).
  - 5 wrong PINs lock that child for 10 minutes, and parallel guesses can't get past the count.
  - A child can't call adult endpoints (403).
- **Tenancy:** another family's child id gets the same 404 as an unknown id. The tenant filter is proven on a `Child`-policy endpoint.
- **Rule 6 and logging:** only ids are logged. A test captures the logs and finds no PIN or name.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Child cookie works only alongside the adult cookie | A standalone child cookie | D-003; a child can never use the app without a grown-up's sign-in on that browser | The parent's 14-day cookie stays on the family device |
| Adult endpoints refuse requests that carry a child session; the parent re-enters their password | Let the adult cookie win | The adult cookie is always in the browser, so without this a child could reach parent pages | The parent types their password to switch back |
| Row lock (`SELECT … FOR UPDATE`) per attempt | Counter-only `ExecuteUpdate` | Serialises guesses on one child and returns the claimed count in one step | Raw SQL names the `families."Children"` table; update it if the table changes. Another family's row is locked for a moment before the filter drops it (no data leaks) |
| 60-minute sliding session cookie | Longer, or fixed expiry | Short-lived as D-003 asks; a session cookie also ends when the browser closes | A child working longer than an idle hour logs in again |
| Lock written after the hash check, repaired on the next try if cut off | Write the lock inside the claim | Keeps the claim transaction short (no slow hash while holding the row lock) | A cut-off fifth try costs one extra 423 before the 10-minute lock starts |
| Wrong-PIN answer tells the child how many tries are left | No count | Kinder for a 9-year-old | Tells a guesser the count (they're capped at 5 per 10 minutes anyway) |

## Known limitations and follow-ups

- **"Adult mode" between child sessions (by design for M1):** when no child is logged in, the browser has only the parent's cookie, so anyone at the picker can open `/parent`. That includes a child who presses "Log out" and then "Parent area", which skips the grown-ups gate. Closing this needs a "kid mode" device lock, or a password check on every visit to the parent area. Suggested for a later slice.
- Forgotten or changed PINs: a parent can't reset a child's PIN yet. A locked child waits 10 minutes.
- `AdultOrChild` policy: not added, because nothing uses it yet. The first slice that needs it adds it.
- The grown-ups gate has no Sign out button. The parent signs in first.
- Test fixture `SetPinStateAsync` builds SQL from a Guid and an int with string interpolation. It is test-only with no injection risk, but it should be moved to a parameterised update.
- No committed Playwright test yet. The plan's one end-to-end flow needs `@playwright/test`, a dependency to ask for.
- M1's "Done when" (a child logs in on a phone-width browser on staging) is checked by Ntsika after merge.

## How to try it

Locally (PowerShell, one command at a time, from the repo root):

```
docker compose up -d
dotnet run --project backend/src/NextGenMinds.Api
```

In a second terminal:

```
cd frontend
npm run dev
```

1. Sign up at http://localhost:3000/signup and add a child on `/parent`.
2. Open http://localhost:3000/login/child, pick the child and type the PIN. You land on "Hi {Name}".
3. Open `/parent`: it asks for the password.
4. Try 5 wrong PINs to see the break message.

On staging after merge: the same steps at phone width. That check closes M1.
