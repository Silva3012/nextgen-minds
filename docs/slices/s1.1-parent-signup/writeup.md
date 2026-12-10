# S1.1 — Parent signs up with consent

| | |
| --- | --- |
| Milestone | M1 |
| Branch / PR | `feature/s1.1-parent-signup` / [#17](https://github.com/Silva3012/nextgen-minds/pull/17) |
| User story | As a parent or guardian, I can create a family account with my consent recorded, sign in and sign out, so that I have a private parent area to add my children to. |
| Relevant decisions | [D-021](../../decisions/D-021-local-migrations.md), [D-003](../../decisions/D-003-authentication.md), [D-015](../../decisions/D-015-postgresql.md), [D-017](../../decisions/D-017-shared-result-shape.md), [D-019](../../decisions/D-019-staging-migrations.md), [D-020](../../decisions/D-020-data-protection-keys.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | M0 |

## What was built

- **User-visible:** a parent opens `/signup` (design screen 1), enters name, email and password, ticks the consent box and lands in their parent area at `/parent`. They can sign out and sign back in at `/signin`. `/privacy` is a placeholder notice. The parent area shows "Add your first child" as the next step (S1.2 builds it).
- **Backend:** the first real database tables and the Families module.
  - `families` schema: `Families`, `Adults` (ASP.NET Core Identity user + `FamilyId`, `DisplayName`, `ConsentGivenAt`, `ConsentVersion`) and Identity's claim/login/token tables. `platform` schema: `DataProtectionKeys`.
  - Endpoints: `POST /auth/signup`, `POST /auth/signin`, `POST /auth/signout`, `GET /auth/me`.
  - Tenancy groundwork (`Shared/Tenancy`): `ICurrentUser`, `ITenantOwned` and a global query filter that S1.2's `Child` will be the first to use.
  - First migration `InitialFamilies`; applied on API start in staging (D-019) and local development (D-021).
- **Frontend:** route groups `(public)` (`/`, `/signup`, `/signin`, `/privacy`) and `(parent)` (`/parent`); `features/families/` (forms, nav, sign-out, TanStack Query mutations, server-side `getCurrentAdult`); shared `TopNav`, `TextField`, `PrimaryButton`, `Providers`.
- **Tests:** new Families integration tests on a real PostgreSQL (Testcontainers; 39 integration tests in the suite) cover every acceptance criterion, including lockout, identical answers for a wrong password and an unknown email, cookie flags outside Development, a copied cookie failing after sign-out, and a cookie accepted by a second API instance. 16 new unit tests (validator, model). 16 new Vitest cases for turning API errors into form messages. A live Playwright run checked the full flow at 390 px and 1280 px, keyboard-only sign-up, and 44 px touch targets.

## Why

Every later feature belongs to a family: children (S1.2), child sessions (S1.3), Quests and portfolios. So the first slice of M1 sets up the database, adult sign-in and the per-family data boundary. Consent is recorded at sign-up because NextGen Minds processes children's information (domain rule 6, POPIA). No family exists without a recorded consent version and time.

## How it works

### Data flow

```mermaid
sequenceDiagram
  participant B as Browser (/signup)
  participant N as Next.js
  participant A as API /auth/signup
  participant S as SignUpService
  participant DB as PostgreSQL
  B->>N: POST /api/auth/signup (JSON)
  N->>A: rewrite to API_BASE_URL/auth/signup
  A->>S: SignUpAsync(request)
  S->>S: SignUpValidator (name, email, password, consent)
  S->>DB: insert Family + Adult (one SaveChanges)
  S->>A: Result<AdultSession, SignUpFailure>
  A-->>B: 201 AdultSession + Set-Cookie ngm.adult
  B->>N: GET /parent
  N->>A: GET /auth/me (cookie forwarded, server side)
  A-->>N: 200 AdultSession
  N-->>B: parent area
```

- **Sign-up:** the endpoint binds JSON and calls `SignUpService`. The pure `SignUpValidator` checks the fields (consent is required). The service creates the `Family` and the `Adult` in one save, with `ConsentGivenAt` from `TimeProvider` and `ConsentVersions.Current` (`2026-12-draft`). Then it signs the adult in. A duplicate email, including the rare race caught by the unique index, returns `409 email_taken`.
- **Sign-in:** `AuthService` uses Identity's `SignInManager` with lockout: 5 failures lock the account for 15 minutes (`423 locked_out`). A wrong password and an unknown email return the same `401 invalid_credentials`.
- **Cookie:** `ngm.adult`, HttpOnly, `SameSite=Lax`, `Secure` outside Development, sliding 14 days. `AdultClaimsPrincipalFactory` adds the family id claim. An API call without a session gets 401, never a redirect.
- **Sign-out:** rotates the adult's security stamp and clears the cookie. `SecurityStampValidator` rechecks the stamp, so a copied cookie stops working.
- **Parent area guard:** the `(parent)` layout and the `/parent` page call `getCurrentAdult()` on the server. It forwards the browser's cookie to `/auth/me` and redirects to `/signin` on 401. With no `ngm.adult` cookie it skips the API call, so public pages still load while the API is asleep.
- **Tenancy:** `AppDbContext.ApplyTenantQueryFilters()` adds `FamilyId == CurrentFamilyId` to every `ITenantOwned` entity. With nobody signed in it matches nothing. It must stay the last call in `OnModelCreating`.

### Key files

| File | Role |
| --- | --- |
| `backend/src/NextGenMinds.Api/Modules/Families/FamiliesModule.cs` | Identity, cookie, data protection and lockout setup |
| `backend/src/NextGenMinds.Api/Modules/Families/AuthEndpoints.cs` | The four `/auth` endpoints; maps `Result` to HTTP |
| `backend/src/NextGenMinds.Api/Modules/Families/Auth/SignUpService.cs`, `AuthService.cs`, `SignUpValidator.cs` | Sign-up, sign-in, sign-out and field rules |
| `backend/src/NextGenMinds.Api/Modules/Families/Model/` | `Family`, `Adult`, `ConsentVersions` |
| `backend/src/NextGenMinds.Api/Shared/Persistence/AppDbContext.cs`, `DatabaseMigration.cs`, `Migrations/` | One DbContext, schemas, migrate-on-start switch |
| `backend/src/NextGenMinds.Api/Shared/Tenancy/` | `ICurrentUser`, `ITenantOwned`, the query filter |
| `frontend/features/families/` | Forms, hooks, `getCurrentAdult`, error mapping |
| `frontend/app/(public)/`, `frontend/app/(parent)/` | Routes |

### Domain and safety rules enforced

- **Rule 5 (children never hold real credentials):** only adults get Identity accounts. Child sessions come in S1.3 and need this adult session.
- **Rule 6 (minimal child data):** no child data is collected yet. The sign-up page says "We keep photos of the work, never of your child." Consent is stored with a version so it can be asked again when the notice changes.
- **Tenancy:** the filter is ready, and `TenantFilterTests` prove it on PostgreSQL.
- **Logging:** only ids are logged. QA found no email, name or password in the API log.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Custom endpoints on `AddIdentityCore` | `MapIdentityApi` | We need consent and a `Family` created with the adult, and 401s instead of redirects | More code to own |
| Cookie auth, no CSRF token | Antiforgery tokens | `SameSite=Lax` plus JSON-only POSTs (a cross-site form gets 415; cross-origin fetch fails the preflight); no CORS is configured | Revisit if we ever add form posts or CORS. `/auth/signout` (no body) could be forced by a same-site page |
| Migrate on API start (D-019) | Migration bundle in the deploy workflow | GitHub runners can't reach the database; staging has one instance | Revisit before production or more than one replica |
| Data protection keys in PostgreSQL (D-020) | Blob + Key Vault | No extra resource; sign-ins survive scale-to-zero | Revisit before production |
| Security stamp checked every 30 minutes (Identity default) | Check on every request | One fewer database read per request | A copied cookie can work for up to 30 minutes after sign-out. Sign-out ends the adult's sessions on every device |
| Lockout per account, no IP rate limit | IP rate limiting | The Next.js proxy hides the client IP, so a per-IP limit would be global | Anyone can lock a parent out for 15 minutes by guessing; a 423 and sign-in timing show that an account exists (sign-up's 409 does too). Revisit with rate limiting before production |
| Password: 10+ characters, no character classes | Identity defaults | NIST guidance; easier for parents | — |
| Placeholder privacy notice, consent version `2026-12-draft` | Wait for the real notice | Unblocks M1 | **Ntsika must write the real POPIA notice before real families sign up**, then bump the version |

## Known limitations and follow-ups

- Out of scope (brief): email confirmation, password reset, account deletion, changing email.
- The consent version exists twice, in the backend `ConsentVersions` and the frontend `consentVersion.ts`. Suggest exposing it from the API later.
- The generated `ProblemDetails` type has no `code` field. The frontend reads it through a type guard.
- If a stale cookie is present while the API is down, `/signin` shows the error page.
- The privacy link inside the consent sentence has a tap area that overlaps the lines above and below it.
- The integration test classes start one PostgreSQL container per test, which is slow. A shared fixture would speed CI up.
- Suggested for S1.2: set `FamilyId` from `ICurrentUser`, never from the request body, and add a cross-family test (family B's cookie on family A's child gives 404).
- Suggested later: `__Host-` cookie prefix outside Development.
- Housekeeping: `frontend/AGENTS.md` (written by `next dev` on every run) is now in `.gitignore`.

## How to try it

Locally (PowerShell, one command at a time, from the repo root):

```
docker compose up -d
dotnet run --project backend/src/NextGenMinds.Api
```

The API creates or updates the tables when it starts ([D-021](../../decisions/D-021-local-migrations.md)). CI's `api-client` job, which only exports OpenAPI and has no database, turns it off. Running `dotnet tool restore` and then `dotnet ef database update --project backend/src/NextGenMinds.Api` still works, but you don't need it.

In a second terminal:

```
cd frontend
npm ci
npm run dev
```

Open http://localhost:3000/signup, create an account, and you land on `/parent`. Sign out, then sign in at `/signin`.

On staging after merge: the API applies the migration on its first start. Open the staging web URL, then `/signup`. The first request after the app has slept takes a few seconds.
