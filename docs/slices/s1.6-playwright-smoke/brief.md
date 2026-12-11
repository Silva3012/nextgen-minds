# Brief — S1.6 Playwright smoke test

| | |
| --- | --- |
| Branch | `feature/s1.6-playwright-smoke` |
| Milestone | M1 follow-up (approved 2026-12-10: `@playwright/test` + CI job) |
| Depends on | S1.5 (merged) |
| Relevant decisions | [D-014](../../decisions/D-014-engineering-standards-and-frontend-tests.md) (Vitest + RTL for units; Playwright for flows), [D-021](../../decisions/D-021-local-migrations.md) |

**User story:** As the team, we want one browser test of the whole M1 flow running on every PR, so that a change that breaks sign-up, child login or kid mode is caught before it merges.

## Acceptance criteria
- `@playwright/test` is a frontend dev dependency (exact version pinned, like the other packages). No other new package.
- `frontend/playwright.config.ts` and one spec in `frontend/e2e/`: runs at phone width (390 px) in Chromium only. Retries 0 locally, at most 1 in CI. Trace only on first retry. Screenshot on failure.
- The flow, with a unique email per run:
  1. Parent signs up (with consent) and lands in the parent area.
  2. Parent adds a child (name, age band, avatar, PIN that isn't easy, e.g. 2580).
  3. Parent presses "Let a child log in"; the picker shows the child.
  4. Child picks their avatar and enters the PIN; child home shows "Hi <name>".
  5. Child logs out; the picker shows again.
  6. Opening `/parent` shows the "Grown-ups only" gate (kid mode).
  7. Parent signs in with the password at the gate; the parent area and the child list show again.
- Selectors use roles, labels and visible text (no test ids unless a control can't be reached any other way).
- New `e2e` CI job in `.github/workflows/ci.yml` on PRs to `develop`: PostgreSQL 17 service, API built and started (Development, migrates at start), web built and started with `next start`, Chromium installed with `npx playwright install --with-deps chromium`, then the spec. Upload the Playwright report as an artifact on failure.
- `npm run e2e` script. Vitest must not pick up `e2e/` files, and ESLint/Prettier/tsc pass with the new files.
- CLAUDE.md "Commands" already lists `npx playwright test`; keep it accurate.

## Out of scope
- More flows, other browsers, visual snapshots, running against staging.
