# Brief — S1.1 Parent signs up with consent

| | |
| --- | --- |
| Branch | `feature/s1.1-parent-signup` |
| Milestone | M1 |
| Depends on | M0 (S0.1–S0.4 merged) |
| Relevant decisions | [D-001](../../decisions/D-001-modular-monolith.md), [D-002](../../decisions/D-002-minimal-apis.md), [D-003](../../decisions/D-003-authentication.md), [D-008](../../decisions/D-008-api-contract.md), [D-014](../../decisions/D-014-engineering-standards-and-frontend-tests.md), [D-015](../../decisions/D-015-postgresql.md), [D-017](../../decisions/D-017-shared-result-shape.md), [D-019](../../decisions/D-019-staging-migrations.md), [D-020](../../decisions/D-020-data-protection-keys.md) |
| Design screen | `docs/design/screens/01-parent-signup.html` |

**User story:** As a parent or guardian, I can create a family account with my consent recorded, sign in and sign out, so that I have a private parent area to add my children to (S1.2).

## Acceptance criteria
- A parent signs up with name, email, password (at least 10 characters) and the consent box ticked. A `Family` and an `Adult` are created in one transaction, the adult is signed in, and lands in the parent area.
- Sign-up without consent is rejected (400 ProblemDetails, field `consent`). Nothing is saved.
- `ConsentGivenAt` (from `TimeProvider`, UTC) and `ConsentVersion` (`"2026-12-draft"`, from config/constant in one place) are stored on the adult.
- A second sign-up with the same email is rejected (409 ProblemDetails, code `email_taken`).
- Sign-in with the right email + password sets the cookie; a wrong password or unknown email gets the same 401 ProblemDetails (no hint which). Identity lockout on: 5 failures → 15 minutes.
- Sign-out clears the cookie. Afterwards `GET /auth/me` returns 401.
- API calls without a session get 401 (never a redirect to a login page).
- The parent area (`/parent`) is only reachable when signed in; otherwise it redirects to `/signin`.
- Sign-ins survive an API restart (D-020).
- Staging: migrations apply on API start (D-019).

## Backend part
- **EF Core foundation** in `Shared/Persistence`: `AppDbContext` gets per-module configuration (`ApplyConfigurationsFromAssembly` or per-module `IEntityTypeConfiguration`), one schema per module (`families` here, `platform` for data-protection keys). First migration in `backend/src/NextGenMinds.Api/Migrations/` (or `Shared/Persistence/Migrations`).
- **Tenancy groundwork:** `ICurrentUser` (reads `FamilyId` / `AdultId` claims from `HttpContext`) and the mechanism for an EF global query filter on tenant-owned entities (`ITenantOwned { Guid FamilyId }`). No tenant-owned entity exists yet besides what Families needs; `Adult` is NOT filtered (sign-in must find it by email). S1.2's `Child` is the first filtered entity. Keep it minimal; one unit/integration test proving the filter applies is enough.
- **Families module** (`Modules/Families/`): `Family` (Id, CreatedAt), `Adult` (ASP.NET Core Identity user, `Guid` key) with `FamilyId`, `DisplayName`, `ConsentGivenAt`, `ConsentVersion`. Identity tables in the `families` schema. Add `FamilyId` as a claim on sign-in (claims principal factory).
- **Identity:** `AddIdentityCore<Adult>` + cookie scheme (not the default UI, not `MapIdentityApi`: we need consent and family creation). Cookie: HttpOnly, `SameSite=Lax`, `Secure` outside Development, sliding 14 days; `OnRedirectToLogin`/`OnRedirectToAccessDenied` return 401/403. Password: min 10 chars, no forced character classes (NIST-style). Unique email. Lockout 5/15 min. No email confirmation (out of scope).
- **Endpoints** (thin; logic in a `SignUpService` / `AuthService` returning `Result<TValue,TError>`, D-017):
  - `POST /auth/signup` → 201 + cookie, body `AdultSession`.
  - `POST /auth/signin` → 200 + cookie, body `AdultSession`.
  - `POST /auth/signout` → 204.
  - `GET /auth/me` → 200 `AdultSession` | 401.
- **Data protection** keys persisted to `AppDbContext` (D-020); application name fixed (`NextGenMinds`).
- **Migrate on startup** behind `Database:MigrateOnStartup`, true only in `appsettings.Staging.json` (D-019). Options pattern with `ValidateOnStart()` where options are added.
- Never log email, name, password or cookie values.
- Approved new packages: `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Design` (PrivateAssets all), `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore`. Versions matching EF Core / ASP.NET 10.0.x already in `Directory.Packages.props`. Use `dotnet-ef` as a local tool (`.config/dotnet-tools.json`) for migrations.

## Contract
```
POST /auth/signup   { name: string (1–80), email: string, password: string (>=10), consent: boolean }
  201 AdultSession | 400 ValidationProblem (name/email/password/consent) | 409 Problem { code: "email_taken" }
POST /auth/signin   { email: string, password: string }
  200 AdultSession | 401 Problem { code: "invalid_credentials" } | 423 or 401 Problem { code: "locked_out" }
POST /auth/signout  204
GET  /auth/me       200 AdultSession | 401
AdultSession        { adultId: uuid, familyId: uuid, displayName: string }
```
Error `code` goes in ProblemDetails extensions. All endpoints appear in OpenAPI with these response types so the generated client is typed.

## Frontend part
- Add `@tanstack/react-query` (approved) with one client `Providers` component in the root layout.
- Regenerate `lib/api/schema.d.ts` (`npm run api:generate`) from this branch's API.
- `features/families/` (components, hooks, api).
- `/signup` — design screen 1: intro panel with the four pillars + "Create your family account" form (name, email, password, consent checkbox with link to `/privacy`, "We keep photos of the work, never of your child."). Submit button "Create account". Field errors from ValidationProblem shown under fields; `email_taken` shown on the email field with a link to sign in. On success → `/parent`.
- `/signin` — same visual language: email, password, error message for 401 / lockout. On success → `/parent`. Link to `/signup`.
- `/privacy` — placeholder page: says the full privacy notice is coming, the version is `2026-12-draft`, and what we keep (no child email, no photos of the child; photos/audio of the work). Plain copy, no legal claims.
- Parent area: route group `(parent)` with layout `/parent`: top nav (NextGen Minds, parent's display name, Sign out button). Layout is a Server Component that calls `/auth/me` with the incoming cookie and redirects to `/signin` on 401. `/parent` page: welcome + empty state "Add your first child" (button disabled or noted as coming next; no add-child form — that's S1.2).
- Top nav on public pages: "Sign in" link (to `/signin`, not the child login).
- `/` keeps the health page for now, plus links to sign up / sign in. (The child Home comes in S1.3/S4.1.)
- Vitest tests for any non-trivial hook/util (e.g. mapping ProblemDetails to field errors).

## Tests
- Backend integration (Testcontainers PostgreSQL, real migrations): sign-up with consent → 201, cookie set, `/auth/me` 200; sign-up without consent → 400 and no rows; duplicate email → 409; sign-in good → 200; sign-in bad password and unknown email → identical 401; lockout after 5; sign-out → `/auth/me` 401; unauthenticated `/auth/me` → 401 (not 302); consent fields stored; restart-safe cookie (keys in DB: a second factory instance using the same DB accepts the cookie).
- Unit: sign-up service rules; tenancy filter.
- Playwright is not required in this slice (the one E2E flow comes later), but QA may add a smoke if cheap.

## Out of scope
- Adding children (S1.2), child login (S1.3).
- Email confirmation, password reset, account deletion, changing email.
- Rate limiting by IP (Next proxy hides client IP; Identity lockout covers brute force for now).
- The real POPIA privacy notice (Ntsika).
