# Brief — S1.4 Parent resets a child's PIN

| | |
| --- | --- |
| Branch | `feature/s1.4-reset-child-pin` |
| Milestone | M1 follow-up (added 2026-12-10 at Ntsika's request) |
| Depends on | S1.3 (merged, PR #19) |
| Relevant decisions | [D-003](../../decisions/D-003-authentication.md), [D-017](../../decisions/D-017-shared-result-shape.md), [D-022](../../decisions/D-022-field-error-codes.md) |
| Design screen | none (parent area, same style as "My children") |

**User story:** As a parent, I can give my child a new PIN, so that a child who forgot their PIN or is locked out can log in again straight away.

## Acceptance criteria
- In "My children", each child has a "New PIN" action. The parent types a new 4-digit PIN twice and saves. The child can log in with it at once; the old PIN no longer works.
- Saving a new PIN clears the child's lockout (`FailedPinAttempts = 0`, `PinLockedUntil = null`).
- Same PIN rules as S1.2: exactly 4 digits; easy PINs refused (`fieldCodes.pin = "pin_too_easy"`).
- Only the child's own family can do it: another family's child or an unknown id → 404 `child_not_found`. No adult → 401. A child session active → 403 `child_session_active` (Adult policy).
- The PIN is never logged or returned.

## Backend part
- `PUT /children/{id}/pin` `{ pin }` in the Families module, `Adult` policy. `ChildrenService.SetPinAsync` (Result, D-017): validate with the existing PIN rules (reuse `ChildValidator`'s PIN checks — don't duplicate), load the child through the tenant filter, hash with `IPasswordHasher<Child>`, clear the lockout, save. Must not race-break S1.3's lockout: an update that resets the count while a login attempt is in flight is fine (the parent's intent wins).
- 204 on success; 400 ValidationProblem with `fieldCodes`; 404 Problem `child_not_found`.

## Contract
```
PUT /children/{id}/pin  { pin: string }
  204 | 400 ValidationProblem (errors.pin, fieldCodes.pin?) | 401 | 403 child_session_active | 404 Problem { code: "child_not_found" }
```

## Frontend part
- Regenerate the client.
- In `ChildList`, a "New PIN" button per child (≥ 44 px) that opens an inline form under that child (PIN + confirm, `type=password`, numeric keypad, `autocomplete="off"`), Save and Cancel. One open at a time. Success: close the form and show "{Name}'s new PIN is saved." Errors mapped like the add-child form (reuse its helpers).
- `useSetChildPin` mutation (TanStack Query).
- Copy for parents, plain.

## Tests
- Integration: success → old PIN 401 `wrong_pin`, new PIN 200; locked child → after reset, logs in; easy PIN → 400 with fieldCodes; malformed PIN → 400; other family's child → 404; no adult → 401; child session → 403; PIN not in logs.
- Vitest for any new logic.

## Out of scope
- Renaming or removing a child, changing avatar or age band.
- Parent's own password change/reset.
