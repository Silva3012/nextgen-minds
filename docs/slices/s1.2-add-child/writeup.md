# S1.2 — Parent adds a child

| | |
| --- | --- |
| Milestone | M1 |
| Branch / PR | `feature/s1.2-add-child` / [#18](https://github.com/Silva3012/nextgen-minds/pull/18) |
| User story | As a signed-in parent, I can add my children (name, avatar, age band, PIN) and see them listed, so that each child can log in with a PIN next. I never see another family's children. |
| Relevant decisions | [D-003](../../decisions/D-003-authentication.md), [D-017](../../decisions/D-017-shared-result-shape.md), [D-021](../../decisions/D-021-local-migrations.md), [D-022](../../decisions/D-022-field-error-codes.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S1.1 |

## What was built

- **User-visible:** on `/parent`, "My children" lists the family's children, each shown as their initial in a coloured circle with their age band. A side panel (below the list on phones) adds a child: name, colour, age band (9–10 or 11–12) and a 4-digit PIN typed twice. The form explains that the child types the PIN to log in and that we don't show it again.
- **Backend:** `Child` in the Families module (`families.Children`): `FamilyId`, `DisplayName`, `NormalizedDisplayName`, `Avatar`, `AgeBand`, `PinHash`, `CreatedAt`. Migration `AddChildren`. `GET /children` and `POST /children` behind a new `Adult` authorization policy. `ChildrenService` and a pure `ChildValidator`.
- **Frontend:** `features/families/`: `children.ts` (avatar and age-band constants, pre-submit checks, error mapping), `useChildren` query and `useAddChild` mutation, `ChildList`, `ChildAvatar`, `AddChildForm`, `AvatarPicker`, `AgeBandPicker`.
- **Tests:** unit tests for every validator rule, including all easy-PIN patterns and hidden characters in names. 25 new integration tests on PostgreSQL cover adding and listing, order, two-family isolation, a `familyId` in the body being ignored, PIN stored only as a hash and never in responses or logs, each validation rule, duplicate names (case, spacing and Unicode form), the seventh child, and 401 without a redirect. 9 new Vitest cases. QA also checked two live families in separate browsers, keyboard-only use and touch targets.

## Why

S1.3's child login needs children with a PIN, and it is the first feature that stores data about children. That makes it the first real test of the per-family boundary built in S1.1: one family must never see another family's children (domain rule on tenancy) and we collect as little about a child as possible (rule 6).

## How it works

### Data flow

1. The parent submits the form. `AddChildForm` checks the obvious things first (name length, 4 digits, both PINs match), then `useAddChild` posts to `/api/children` through the Next.js rewrite, with the adult cookie.
2. `ChildrenEndpoints` (policy `Adult`: adult cookie and a family claim) passes the request to `ChildrenService.AddChildAsync`.
3. `ChildValidator` checks the fields. The service then:
   - takes `FamilyId` from `ICurrentUser`, never from the body;
   - checks the family has fewer than 6 children;
   - trims and normalises the name (NFC, then upper case) for the unique check;
   - hashes the PIN with Identity's `PasswordHasher<Child>`;
   - saves. A race on the same name hits the unique index (`FamilyId`, `NormalizedDisplayName`) and returns `409 child_name_taken`.
4. The response is a `ChildSummary` (no PIN, no hash). The mutation invalidates the `children` query, so the list refetches.
5. `GET /children` relies on the S1.1 global query filter: `Child` is `ITenantOwned`, so EF adds `FamilyId = <signed-in family>` to every query.

### Key files

| File | Role |
| --- | --- |
| `backend/src/NextGenMinds.Api/Modules/Families/Children/ChildrenService.cs` | Add and list; family limit; hashing; name race |
| `backend/src/NextGenMinds.Api/Modules/Families/Children/ChildValidator.cs` | Field rules, easy-PIN rule, hidden characters |
| `backend/src/NextGenMinds.Api/Modules/Families/Children/ChildrenEndpoints.cs` | Thin endpoints; maps `Result` to HTTP |
| `backend/src/NextGenMinds.Api/Modules/Families/Model/Child.cs` | The entity (`ITenantOwned`) |
| `backend/src/NextGenMinds.Api/Modules/Families/AuthPolicies.cs` | `Adult` policy |
| `frontend/features/families/children.ts` | Constants, pre-submit checks, error mapping |
| `frontend/features/families/components/AddChildForm.tsx`, `ChildList.tsx` | The UI |

### Domain and safety rules enforced

- **Tenancy:** global filter on `Child` and `FamilyId` from the session only. Tested at API level with two families and with an injected `familyId`.
- **Rule 5 (children never hold real credentials):** a child gets only a 4-digit PIN, stored as a hash, usable only where an adult is signed in (S1.3).
- **Rule 6 (minimal child data):** name or nickname, a colour, an age band. No email, surname, birth date or photo.
- **Logging:** ids only. A test captures every log message and finds no name or PIN.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Age bands `9-10` / `11-12` | Birth year or exact age | Less child data; enough to pitch a Quest | The Quest generator still uses `9-12`; S2.1 decides whether to pass the band through |
| Six colour avatars with the child's initial | Picture avatars | Matches design screen 2; no assets; no photos of children | Picture avatars could come later |
| 4-digit PIN with an easy-PIN rule | 6 digits, or no rule | Design shows 4 dots; easy for 9-year-olds; the rule blocks the most-guessed PINs | 10,000 combinations; S1.3's lockout (5 tries → 10 minutes) and the adult-session requirement carry the security |
| PIN hashed with Identity's `PasswordHasher` (PBKDF2) | A faster hash | Already in the project; slow hashing makes an offline guess of a 4-digit PIN cost more | A leaked hash is still guessable offline (only 10,000 values); the real protection is the database and the lockout |
| At most 6 children, checked by count | A database constraint | Simple | Two simultaneous adds could make 7. Harmless; revisit if it matters |
| `pin_too_easy` sent as a message prefix | `fieldCodes` extension | What the brief allowed | [D-022](../../decisions/D-022-field-error-codes.md) proposes moving to `fieldCodes` in S1.3 |
| List fetched on the client | Server `initialData` | Simple with TanStack Query | A short "Loading your children…" on first paint |

## Known limitations and follow-ups

- Out of scope: editing or removing a child, changing a PIN, child login (S1.3).
- D-022 accepted: S1.3 moves `pin_too_easy` to the `fieldCodes` extension.
- For S1.3: move `/auth/me` to the `Adult` policy once a child cookie scheme exists. `HttpCurrentUser` must give the family id from the child's session on child endpoints, or the filter returns nothing (safe, but broken).
- No committed Playwright test yet. The plan's one end-to-end flow needs `@playwright/test`, a dependency to ask for when that flow is built.
- The API sends avatar and age band as plain strings in OpenAPI. The frontend keeps its own copy of the lists.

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

Sign up at http://localhost:3000/signup and add a child on `/parent`. Try `1234` as a PIN to see the easy-PIN message. Sign up as a second parent in a private window: their list is empty.

On staging after merge, the API applies the new migration on its first start.
