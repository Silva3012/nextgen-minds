# Brief — S1.2 Parent adds a child

| | |
| --- | --- |
| Branch | `feature/s1.2-add-child` |
| Milestone | M1 |
| Depends on | S1.1 (merged, PR #17) |
| Relevant decisions | [D-003](../../decisions/D-003-authentication.md), [D-017](../../decisions/D-017-shared-result-shape.md), [D-021](../../decisions/D-021-local-migrations.md) |
| Design screen | none for the parent side; avatars follow the initial-in-a-circle style of `02-child-login.html` |

**User story:** As a signed-in parent, I can add my children (name, avatar, age band, PIN) and see them listed, so that each child can log in with a PIN next (S1.3). I never see another family's children.

## Acceptance criteria
- A signed-in parent adds a child with a display name, an avatar, an age band and a 4-digit PIN (typed twice). It appears in "My children" on `/parent`.
- `GET /children` returns only the signed-in family's children, ordered by when they were added. Another family's parent never sees them; asking for them is impossible through the API.
- The PIN is stored only as a hash (ASP.NET Core Identity `PasswordHasher<Child>`). It is never returned, logged or shown again.
- Validation (400 ValidationProblem, field keys as below): display name 1–30 characters after trimming; display name unique within the family (case-insensitive, 409 `child_name_taken`); avatar from the fixed list; age band `9-10` or `11-12`; PIN exactly 4 digits and not an easy one (`0000`…`9999` repeats, `0123`/`1234`/…/`6789` ascending, `9876`/…/`3210` descending → `pin_too_easy`); at most 6 children per family (409 `child_limit_reached`).
- Without an adult session: 401.
- `FamilyId` comes from the signed-in adult (`ICurrentUser`), never from the request body.
- No child email, surname, birth date or photo is collected (domain rule 6).

## Backend part
- `Child` entity in the Families module (`families.Children`): `Id`, `FamilyId` (`ITenantOwned`, so the S1.1 query filter applies), `DisplayName`, `Avatar`, `AgeBand`, `PinHash`, `CreatedAt` (`TimeProvider`). Unique index on (`FamilyId`, normalised display name). Migration `AddChildren`; run `dotnet format backend` after adding it.
- Fields for S1.3's lockout (`FailedPinAttempts`, `LockedUntil`) are NOT added here; S1.3 adds them in its own migration.
- `Adult` authorization policy: authenticated with the adult cookie scheme and a family claim. Apply it to `/children` (S1.3 adds `Child` / `AdultOrChild`).
- `ChildrenService` (Result<TValue,TError>, D-017) with `AddChildAsync` and `ListChildrenAsync`; `ChildValidator` pure, one rule per concern where it keeps things clear. `AvatarKeys` and `AgeBands` as constants in one place each.
- Avatars: fixed keys `create`, `discover`, `engineer`, `build`, `accent`, `warning` (the frontend draws the child's initial in that token colour). The API rejects anything else.
- Endpoints (thin): `GET /children` → 200 `ChildSummary[]`; `POST /children` → 201 `ChildSummary` | 400 | 409.
- Never log display names or PINs; log ids only.

## Contract
```
POST /children  { displayName: string, avatar: "create"|"discover"|"engineer"|"build"|"accent"|"warning", ageBand: "9-10"|"11-12", pin: string }
  201 ChildSummary | 400 ValidationProblem (displayName/avatar/ageBand/pin; pin may carry code pin_too_easy in the message) | 401
  | 409 Problem { code: "child_name_taken" | "child_limit_reached" }
GET  /children  → 200 ChildSummary[] | 401
ChildSummary    { id: uuid, displayName: string, avatar: string, ageBand: string, createdAt: date-time }
```
If OpenAPI can describe the avatar/age band as enums cheaply, do; otherwise strings plus validation is fine.

## Frontend part
- Regenerate `lib/api/schema.d.ts` from this branch's API.
- `features/families/` (or a new `features/children/` if cleaner): `useChildren` query, `useAddChild` mutation (invalidates the list), `ChildList`, `ChildAvatar` (initial in a token-coloured circle, matching screen 2), `AddChildForm`.
- `/parent`: replace the "Add your first child" empty state with "My children": the list (or an empty state when none) plus the add-child form (name, avatar picker as real radio buttons, age band, PIN + confirm PIN with `inputMode="numeric"`, `autocomplete="off"`). Field errors from the API under the fields; the two PIN boxes must match before submit. On success the form clears and the list updates.
- Parent-facing copy, short and plain. Explain that the PIN is what the child types to log in and that we don't show it again.
- 44 px touch targets, labels, keyboard use; phone to laptop.
- Vitest for non-trivial logic (e.g. PIN match/format helper, error mapping additions).

## Tests
- Integration (Testcontainers): add child → 201 and appears in GET; family B never sees family A's children (GET as B, and the DB row has A's `FamilyId` even if the body tried to send another); PIN stored hashed (not the plain digits) and absent from responses; each validation rule (name length, duplicate name case-insensitive, avatar, age band, PIN format, easy PIN, seventh child); 401 without a session.
- Unit: `ChildValidator` rules including all easy-PIN patterns.

## Out of scope
- Child login, PIN pad, child session, PIN lockout (S1.3).
- Editing, removing a child, changing a PIN.
- Any child-facing screen.
