# Run log — S1.1 Parent signs up with consent

Append-only, newest at the bottom.

---

## 2026-12-09 11:50 — slice started
M1 plan approved by Ntsika ("go", 13:44 SAST). Approved with it: packages `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Design`, `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore`, npm `@tanstack/react-query`; [D-017](../../decisions/D-017-shared-result-shape.md) accepted; [D-019](../../decisions/D-019-staging-migrations.md) and [D-020](../../decisions/D-020-data-protection-keys.md) recorded as Accepted. Email confirmation and password reset out of M1. Privacy notice is a placeholder (`2026-12-draft`).

## 2026-12-09 12:05 — backend handoff
Backend done: Families module, Identity cookie auth, tenancy groundwork, first migration. 341 unit + 22 integration tests green. Lockout returns 423 `locked_out` (5th failure). No CSRF token: SameSite=Lax + JSON-only POSTs (flagged for review).

Contract:
```
POST /auth/signup  { name, email, password, consent } → 201 AdultSession | 400 ValidationProblem | 409 {code:"email_taken"}
POST /auth/signin  { email, password } → 200 AdultSession | 401 {code:"invalid_credentials"} | 423 {code:"locked_out"}
POST /auth/signout → 204
GET  /auth/me → 200 AdultSession | 401
AdultSession { adultId, familyId, displayName }
```
Notes: run `dotnet format backend` after any `dotnet ef migrations add`; `dotnet tool restore` before `dotnet ef`. Migrate-on-start is on only in `appsettings.Staging.json`.

## 2026-12-09 12:20 — frontend handoff
Frontend done: `@tanstack/react-query` 5.108.7 (approved), `features/families/`, routes `/signup` (design 01), `/signin`, `/privacy` (placeholder, `2026-12-draft`), `(parent)/parent` guarded by a server-side `/auth/me` call. Lint, typecheck, 27 Vitest tests, format and build green. Manual Playwright run at 390 px and 1280 px: sign-up → parent → sign out → sign in, field errors, duplicate email, wrong password all behave. Lockfile also normalised to match `package.json` (exact pins). Not exercised live: lockout, API unreachable, keyboard-only.
Gap (non-blocking): generated `ProblemDetails` has no `code` property; frontend reads it with a type guard.

## 2026-12-09 12:35 — QA report: PASS (one minor defect)
All 10 acceptance criteria pass (tests or live Playwright check at 390 px and 1280 px, keyboard-only sign-up included). Added `SignUpEdgeCaseTests` (15 cases: lengths, missing consent, case-insensitive email, cookie flags outside Development, sign-out). Backend 341 unit + 37 integration green; frontend lint/typecheck/27 tests/format/build green. No PII in API logs.
Defect 1 (frontend, minor): top-nav links (28 px, 23 px), consent checkbox (22 px) and the inline privacy link are under the 44 px touch-target rule. Routed to frontend with the review findings.
Housekeeping: `frontend/AGENTS.md` is written by `next dev` on every run; removed and added to `.gitignore`.

## 2026-12-09 12:45 — review verdict: CHANGES REQUESTED (1 blocking)
Blocking: `SignUpFailure.cs` holds two public types (split `SignUpFailureKind`). Security, tenancy, migrations, module rules, logging and frontend standards checked with no breach.
Routed in the same round: backend — allow any email characters Identity's username rule rejects (e.g. `o'brien@…`), wire `SecurityStampValidator` so sign-out invalidates copied cookies, `TryAdd` for cross-cutting registrations; frontend — 44 px touch targets (QA defect 1), send a signed-in parent from `/signin` and `/signup` to `/parent`, reuse `PrimaryButton` in `ParentWelcome`.
Left for later (in the write-up): sign-in timing/423 enumeration and lockout-DoS (revisit with IP rate limiting before production), `__Host-` cookie prefix, shared Testcontainers fixture, API-exposed consent version. S1.2 must set `FamilyId` from `ICurrentUser`, never the body, with a cross-family 404 test.

## 2026-12-09 13:15 — review fixes (round 1)
Backend: `SignUpFailureKind` in its own file; any email characters allowed as user names (`o'brien@…` signs up, tested); `SecurityStampValidator` wired and sign-out rotates the stamp, so a copied cookie stops working (tested with a zero interval; default interval 30 min, and sign-out ends the adult's sessions on every device); `TryAddSingleton(TimeProvider.System)`. 341 unit + 39 integration green.
Frontend: touch targets measured at 390 px (nav links 44, consent label 79, privacy link 47, buttons ≥ 44); `/signin` and `/signup` send a signed-in parent to `/parent`; `ParentWelcome` reuses `PrimaryButton`. Lint/typecheck/27 tests/build green.
Orchestrator: `getCurrentAdult` skips the API call when there is no `ngm.adult` cookie, so public pages don't fail while the API is down or asleep.

## 2026-12-09 13:30 — re-review: APPROVE
Blocking item fixed; fixes checked (stamp validator wiring, TwoFactorRememberMe scheme, redirects, cookie short-circuit, touch targets). Non-blocking notes carried into the write-up.

## 2026-12-09 13:40 — write-up and PR
Rebased on `develop` (PR #16 merged). Build clean; 348 unit + 39 integration tests, frontend lint/typecheck/27 tests/format green. [writeup.md](writeup.md).
PR: https://github.com/Silva3012/nextgen-minds/pull/17

## 2026-12-10 14:20 — follow-up: local migrate-on-start
Ntsika's local run failed with `relation "families.Adults" does not exist` (migrations only ran on staging). With Ntsika's approval: `Database:MigrateOnStartup` is now on in `appsettings.Development.json` ([D-021](../../decisions/D-021-local-migrations.md)). The health test factory turns it off explicitly, because `WebApplicationFactory` runs as Development. The write-up's "How to try it" is updated.
Follow-up 2026-12-10: Identity packages bumped 10.0.15 → 10.0.16 (new advisory GHSA-47j5-f64q-w7xc failed restore in CI); CI api-client job sets `Database__MigrateOnStartup=false` (no database there).
