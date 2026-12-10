# S1.4 — Parent resets a child's PIN

| | |
| --- | --- |
| Milestone | M1 follow-up (added 2026-12-10) |
| Branch / PR | `feature/s1.4-reset-child-pin` / [#20](https://github.com/Silva3012/nextgen-minds/pull/20) |
| User story | As a parent, I can give my child a new PIN, so that a child who forgot their PIN or is locked out can log in again straight away. |
| Relevant decisions | [D-003](../../decisions/D-003-authentication.md), [D-017](../../decisions/D-017-shared-result-shape.md), [D-022](../../decisions/D-022-field-error-codes.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S1.3 |

## What was built

- **User-visible:** in "My children" on `/parent`, each child has a "New PIN" button. It opens a small form under that child (new PIN and confirm). Saving shows "{Name}'s new PIN is saved." The child can log in with it at once, even if they were locked out, and the old PIN stops working.
- **Backend:** `PUT /children/{id}/pin` (`Adult` policy) and `ChildrenService.SetPinAsync`. PIN rules are reused from `ChildValidator`. A new 404 `child_not_found`.
- **Frontend:** `SetPinForm`, the "New PIN" button in `ChildList` (one form open at a time), and the `useSetChildPin` mutation. `checkPinPair` and the field-error mapping are now shared with the add-child form.
- **Tests:** `ChildPinResetTests` checks that the old PIN stops working and the new one works; that a locked child is cleared; that the failed count resets; easy, malformed and missing PINs; another family's child and unknown ids (404); no adult (401); a child session (403); and that the PIN appears in no response or log. Unit tests cover the validator overload, and Vitest covers `checkPinPair` and `toSetPinErrors`. QA ran it live at 390 px, including a locked child who logged in right after a reset.

## Why

S1.3 added a 10-minute lockout and nothing else. A child who forgot their PIN had no way back in, and neither did a parent who wanted to change it. Ntsika asked for this follow-up before M2.

## How it works

1. The parent saves the form. `SetPinForm` checks the two PINs match, then `useSetChildPin` sends `PUT /api/children/{id}/pin`.
2. The endpoint (`Adult` policy: an adult with no child session) calls `SetPinAsync`.
3. The service:
   - checks the PIN with the same rules as adding a child (4 digits, not easy);
   - loads the child through the per-family filter (another family's child → 404);
   - hashes the new PIN;
   - in one `ExecuteUpdate`, sets the hash and clears `FailedPinAttempts` and `PinLockedUntil`.

   The update is also family-filtered.
4. 204. The form closes and shows the saved message.

**Racing a login:** S1.3's login can rewrite the stored hash ("rehash" when the hashing settings change). That write is now compare-and-swap: it only updates if the hash is still the one the login checked. So a parent's new PIN always wins.

### Key files

| File | Role |
| --- | --- |
| `backend/src/NextGenMinds.Api/Modules/Families/Children/ChildrenService.cs` | `SetPinAsync` |
| `backend/src/NextGenMinds.Api/Modules/Families/Children/ChildrenEndpoints.cs` | `PUT /children/{id}/pin` |
| `backend/src/NextGenMinds.Api/Modules/Families/Children/ChildValidator.cs` | Shared PIN rules |
| `backend/src/NextGenMinds.Api/Modules/Families/ChildSessions/ChildSessionService.cs` | Compare-and-swap rehash |
| `frontend/features/families/components/SetPinForm.tsx`, `ChildList.tsx` | The UI |
| `frontend/features/families/children.ts` | Shared PIN checks and error mapping |

### Domain and safety rules enforced

- **Tenancy:** both the load and the update go through the family filter, and the 404 is tested.
- **Rule 5:** only the parent can set a PIN. A child session gets 403.
- **Logging:** child id only. A test checks that no PIN appears in the logs.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Parent types the new PIN | The app generates one | Parent and child choose one they'll remember | None now |
| Reset also clears the lockout | Separate "unlock" button | One action covers both "forgot" and "locked" | — |
| No old-PIN check | Ask for the old PIN | The parent is the authority; the child may have forgotten it | — |
| Compare-and-swap on the login rehash | Lock the row for the rehash | One extra condition, no extra round trip | No deterministic test of the race (hard to force); the reasoning is in the run log |

## Known limitations and follow-ups

- Out of scope: renaming or removing a child, changing avatar or age band, parent password change or reset.
- Found while building (app-wide, not this slice): a body field with the wrong JSON type, such as `{"pin": 2486}`, returns 500 instead of 400. Suggested as a small `fix/` branch.
- The saved message stays until another form opens.

## How to try it

Locally: `docker compose up -d`, `dotnet run --project backend/src/NextGenMinds.Api`, and `npm run dev` in `frontend`.

1. Sign up and add a child.
2. Lock them out with 5 wrong PINs at `/login/child`.
3. In the parent area, sign in again, press "New PIN" and save a new one.
4. The child logs in with it at once.
