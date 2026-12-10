# S1.5 — Kid mode

| | |
| --- | --- |
| Milestone | M1 follow-up (added 2026-12-10 at Ntsika's request) |
| Branch / PR | `feature/s1.5-kid-mode` / [#21](https://github.com/Silva3012/nextgen-minds/pull/21) |
| User story | As a parent, when I hand the device to my child, the parent area stays locked behind my password, even after my child logs out, so that my child can't open my settings by logging out first. |
| Relevant decisions | [D-003](../../decisions/D-003-authentication.md), [D-017](../../decisions/D-017-shared-result-shape.md), [D-020](../../decisions/D-020-data-protection-keys.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S1.3 (child login). Rebased on S1.4 (PIN reset) after it merged. |

## What was built

- **User-visible:**
  - In the parent area, "Let a child log in" is now a button. It turns on kid mode for this browser, then opens the child picker (`/login/child`).
  - While kid mode is on, `/parent` shows the "Grown-ups only" gate with "Kid mode is on. Enter your password to open the parent area." This holds even after the child logs out.
  - The parent leaves kid mode by signing in with their password at the gate, or by signing out.
  - The browser Back button can't bring back the parent page after kid mode starts.
- **Backend:**
  - A third cookie scheme, `KidMode` (`ngm.kidmode`). It holds the family id and adult id.
  - `POST /auth/kid-mode` returns 204 and sets the cookie, or 401 when no adult is signed in.
  - `GET /auth/child-session/choices` returns the family's children for the picker: id, name and avatar only.
  - A successful child login also turns kid mode on. Sign-in success and sign-out clear it. Child logout and a wrong password leave it on.
  - The `Adult` policy (and the default policy) now refuses kid mode as well as a child session: 403 `kid_mode_on` or `child_session_active`.
  - No new tables or migrations.
- **Frontend:**
  - `LetChildLogInButton` (new).
  - `toAdultLock()` maps the two 403 codes to a lock state. `getCurrentAdult` uses it to return a `kid-mode` state, and the `(parent)` layout and page show the gate.
  - The picker reads from `useChildChoices` (new), not `/children`.
  - Lock and identity changes use `router.replace` + `router.refresh()` and clear the TanStack Query cache.
- **Tests:**
  - Integration (`KidModeEndpointTests`, 16 tests): cookie flags; 401 with no adult; 403 `kid_mode_on` on `/children`, `/auth/me`, `POST /children` and `PUT /children/{id}/pin`; a child session takes priority; child login turns kid mode on; child logout keeps it on; sign-in clears it and a wrong password doesn't; sign-out clears it; the picker endpoint is family-scoped, ordered and has only three fields; another family's marker changes nothing and opens nothing; the OpenAPI spec lists the new paths.
  - Unit (`KidModeCheckTests`, 5): no marker, matching marker, same family but another adult, other family, child cookie present.
  - Vitest: `toAdultLock` cases.
  - Totals at the end of the slice: 423 unit, 128 integration, 61 Vitest.

## Why

S1.3 left a known gap. A child's session ends when they log out, and the parent's cookie is still in the browser, so the child could log out and then open `/parent`. Children never hold real credentials (domain rule 5), so the parent's session in a shared browser has to stay locked while the device is with the child. This closes the gap before M2 adds more parent-only actions (approving Quests).

## How it works

### Data flow

```mermaid
sequenceDiagram
    participant P as Parent (browser)
    participant W as Next.js
    participant A as API
    P->>W: Press "Let a child log in"
    W->>A: POST /auth/kid-mode (ngm.adult)
    A-->>W: 204 + Set-Cookie ngm.kidmode
    W->>P: replace → /login/child, clear cached data
    P->>A: GET /auth/child-session/choices
    A-->>P: [{childId, displayName, avatar}]
    Note over P,A: child logs in, then out (ngm.kidmode stays)
    P->>W: open /parent
    W->>A: GET /auth/me
    A-->>W: 403 { code: "kid_mode_on" }
    W->>P: Grown-ups only gate
    P->>A: POST /auth/signin (password)
    A-->>P: 200, ngm.kidmode cleared
```

The lock is decided in one place, `KidModeCheck.GetStatusAsync`.
1. The adult cookie must already be authenticated. With no adult, the request gets 401 before any of this runs.
2. A valid child cookie returns `ChildSessionActive`.
3. A kid-mode marker returns `KidModeOn` only when its family id and adult id match the signed-in adult.
4. Anything else returns `Off`.

`NoKidModeHandler` fails the `Adult` policy unless the status is `Off`. `ChildAwareAuthorizationResultHandler` calls the same check to choose the 403 code. If the status is `Off`, it falls through to the default handler.

The marker is never added to any policy's `AuthenticationSchemes`. It carries a `FamilyId` claim, so it would satisfy those policies by itself. A comment in `FamiliesModule.cs` warns against this. As a result, the marker can only take access away, never grant it.

### Key files

| File | Role |
| --- | --- |
| `backend/.../Families/KidMode/KidModeCheck.cs` | The single decision: child session / kid mode on / off |
| `backend/.../Families/KidMode/KidModeCookie.cs`, `KidModeAuth.cs` | Issue and clear the marker; scheme name and 400-day lifetime |
| `backend/.../Families/KidMode/KidModeService.cs` | `TurnOnAsync` → `Result<bool, KidModeFailure>` |
| `backend/.../Families/Authorization/NoKidModeHandler.cs` | Fails the `Adult` policy when locked |
| `backend/.../Families/Authorization/ChildAwareAuthorizationResultHandler.cs` | 403 problem with `kid_mode_on` / `child_session_active` |
| `backend/.../Families/FamiliesModule.cs` | Registers the scheme and the endpoints |
| `backend/.../Shared/Tenancy/AdultPrincipalExtensions.cs` | `FindAdultIdentity()`, shared with `HttpCurrentUser` |
| `frontend/features/families/problems.ts` | `toAdultLock()` |
| `frontend/features/families/api/getCurrentAdult.ts` | Adult state, now with `kid-mode` |
| `frontend/features/families/components/LetChildLogInButton.tsx` | Turns kid mode on and opens the picker |
| `frontend/features/child-session/hooks/useChildChoices.ts` | Picker data |

### Domain and safety rules enforced

- **Rule 5 (children never hold real credentials):** kid mode keeps the parent's session locked while a child is using the device. Only the parent's password unlocks it. Tested in `KidModeEndpointTests`.
- **Rule 6 (minimal child data):** the picker endpoint returns only id, name and avatar. It has no age band and no PIN data.
- **Tenancy:** the picker endpoint goes through the EF tenant filter, and a test checks another family's children never appear.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| A separate signed marker cookie | A flag in the database on the adult, or a claim inside the adult cookie | Per browser, not per account: a parent signed in on a laptop isn't locked by kid mode on a phone. It needs no schema change, and the adult cookie stays unchanged. | One more cookie to reason about. Revisit if we add server-side session management. |
| Password to leave kid mode | A short parent PIN | Simplest, and no new secret to store or reset | Typing a password on a phone is slower. Revisit if parents complain (it was out of scope in the brief). |
| A mismatched marker is ignored | Treat any marker as a lock | Another account's leftover cookie can't lock this adult out, and ignoring a marker never grants access | A second parent in the same family isn't locked by the first parent's marker (sign-in clears it anyway) |
| 400-day, non-sliding marker | Same 14-day sliding life as the adult cookie | The marker only slides when an `Adult` endpoint runs, so it could expire while the adult cookie lives on, which would unlock the area | In theory a lock longer than 400 days lapses. Every child login re-issues it. |
| Child login also turns kid mode on | Only the button does | Covers a parent who typed `/login/child` | After any child login, the parent must type their password again. That is intended. |
| `queryClient.clear()` on kid mode, child login/logout and sign-out | Remove only the `children` query | Each of these changes who is using the browser, so no cached data should survive. It also covers future adult queries. | Pages refetch what they need, which costs one extra request each |

## Known limitations and follow-ups

- No timed auto-exit and no parent PIN. Both were out of scope in the brief.
- If a family later has two parents, the second parent isn't locked by the first parent's marker. This is by design: the marker belongs to the adult who handed over the device.
- If `KidModeFailure` gets more values, the endpoint should switch on the error instead of always returning 401.
- An end-to-end Playwright test of this flow comes in S1.6.

## How to try it

1. `docker compose up -d`, `dotnet run --project backend/src/NextGenMinds.Api`, `cd frontend && npm run dev`.
2. Sign up, add a child (use a PIN that isn't easy, like 2580), then press "Let a child log in".
3. Pick the child, enter the PIN, then log out. Open `/parent`: you see "Kid mode is on".
4. Press Back a few times: the children list never appears.
5. Enter the password at the gate. The parent area opens again.
