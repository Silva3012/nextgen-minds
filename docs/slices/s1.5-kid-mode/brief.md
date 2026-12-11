# Brief — S1.5 Kid mode

| | |
| --- | --- |
| Branch | `feature/s1.5-kid-mode` |
| Milestone | M1 follow-up (added 2026-12-10 at Ntsika's request) |
| Depends on | S1.3 (merged). Independent of S1.4 (PR #20); rebase if it merges first. |
| Relevant decisions | [D-003](../../decisions/D-003-authentication.md), [D-020](../../decisions/D-020-data-protection-keys.md) |
| Design screen | none new (picker = screen 2; gate = S1.3's "Grown-ups only") |

**User story:** As a parent, when I hand the device to my child, the parent area stays locked behind my password, even after my child logs out, so that my child can't open my settings by logging out first.

## Acceptance criteria
- Pressing "Let a child log in" in the parent area turns on **kid mode** for this browser, then opens `/login/child`. A child logging in also turns kid mode on (covers a parent who typed the URL).
- While kid mode is on, every `Adult`-policy endpoint (`/children`, `PUT /children/{id}/pin`, `/auth/me`, and the default policy) returns 403 `kid_mode_on` (or `child_session_active` when a child is logged in), even when no child is logged in.
- A child logging out (`DELETE /auth/child-session`) leaves kid mode on: the picker shows again and the parent area still asks for the password.
- Kid mode ends only when the adult signs in again with their password (`POST /auth/signin`) or signs out.
- The picker works in kid mode: it lists the family's children (id, name, avatar only) from a kid-mode-safe endpoint.
- Kid mode belongs to the signed-in adult's family: a kid-mode cookie from another session/family doesn't unlock or lock anything else (treat a mismatched marker as absent... and it can never grant access, only take it away).
- No adult signed in → kid mode can't be turned on (401).

## Backend part
- **Kid-mode marker**: a third cookie scheme `KidMode` (cookie `ngm.kidmode`; HttpOnly, `SameSite=Lax`, `Secure` outside Development; persistent, same 14-day lifetime as the adult cookie so it can't silently lapse before the adult cookie; claims: family id, adult id). Shared data protection (D-020).
- `POST /auth/kid-mode` (`AdultCookie` policy) → 204 + cookie. `POST /auth/child-session` success also issues it. `POST /auth/signin` success and `POST /auth/signout` clear it (alongside the child cookie). `DELETE /auth/child-session` does not.
- Generalise S1.3's `NoChildSessionRequirement` (rename if clearer, e.g. `NoKidModeRequirement`) so the `Adult` policy (and the default policy) fails when a valid child session **or** a valid kid-mode marker for the same family is present. The result handler returns 403 with `code: child_session_active` when a child session is present, else `kid_mode_on`.
- **Picker endpoint**: `GET /auth/child-session/choices` (`AdultCookie` policy) → 200 `ChildChoice[]` `{ childId, displayName, avatar }` for the adult's family (tenant filter), ordered like `/children`. No age band, no PIN data.
- Keep the code that decides "is kid mode on" in one place.

## Contract
```
POST /auth/kid-mode                 204 + Set-Cookie ngm.kidmode | 401
GET  /auth/child-session/choices    200 ChildChoice[] | 401
ChildChoice { childId: uuid, displayName: string, avatar: string }
Adult-policy endpoints in kid mode: 403 Problem { code: "kid_mode_on" } (or "child_session_active" when a child is logged in)
POST /auth/signin (success), POST /auth/signout: also clear ngm.kidmode
DELETE /auth/child-session: unchanged (kid mode stays on)
```

## Frontend part
- Regenerate the client.
- "Let a child log in" (parent area) becomes a button: POST `/auth/kid-mode`, then navigate to `/login/child`.
- `/login/child` picker uses `GET /auth/child-session/choices` (works in kid mode).
- `getAdultState()` treats 403 `kid_mode_on` like `child_session_active` (the "Grown-ups only" gate shows on `/parent`). Gate copy can stay; optionally mention "Kid mode is on."
- `/signin` and `/signup` while in kid mode still show the forms (signing in ends kid mode).
- On the picker, the "Parent area" link and the "Add child" tile lead to the gate (that's fine).

## Tests
- Integration: kid mode on → `/children`, `/auth/me`, `PUT /children/{id}/pin` (if S1.4 merged) 403 `kid_mode_on`; child logs in and out → still 403; adult sign-in → 200 again and cookie cleared; sign-out clears it; child login without prior kid mode turns it on; choices endpoint works in kid mode and is family-scoped; no adult → 401 on POST /auth/kid-mode; a kid-mode cookie from family B in family A's browser doesn't affect A (or is rejected) and never grants access; cookie flags.
- Vitest for the adult-state mapping.

## Out of scope
- A PIN or shorter "parent PIN" to leave kid mode (password only).
- Timed auto-exit of kid mode.
