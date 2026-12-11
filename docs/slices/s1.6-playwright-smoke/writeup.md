# S1.6 — Playwright smoke test

| | |
| --- | --- |
| Milestone | M1 follow-up (approved 2026-12-10) |
| Branch / PR | `feature/s1.6-playwright-smoke` / [#22](https://github.com/Silva3012/nextgen-minds/pull/22) |
| User story | As the team, we want one browser test of the whole M1 flow running on every PR, so that a change that breaks sign-up, child login or kid mode is caught before it merges. |
| Relevant decisions | [D-014](../../decisions/D-014-engineering-standards-and-frontend-tests.md), [D-021](../../decisions/D-021-local-migrations.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S1.5 |

## What was built

- **User-visible:** nothing changes for users. The only app change is an accessible name on the parent's child list ("Your children"), which screen readers now announce.
- **Test:** `frontend/e2e/m1-smoke.spec.ts` is one Playwright test with seven steps, run at phone size (390 × 844) in Chromium:
  1. A parent signs up.
  2. The parent adds a child.
  3. The parent presses "Let a child log in".
  4. The child picks their avatar and enters the PIN.
  5. The child logs out.
  6. `/parent` shows the "Grown-ups only" gate.
  7. The parent's password opens the area again.

  Each step checks what the user should now see (URL, heading, the child in the list), not only that a click happened.
- **Tooling:** `@playwright/test` 1.66.0 (pinned exactly), `npm run e2e`, `frontend/playwright.config.ts`. Vitest skips `e2e/`, and ESLint and Prettier skip the report folders.
- **CI:** a new `e2e` job on every PR to `develop`.
  - It uses a PostgreSQL 17 service container.
  - It builds the API and the web app, installs Chromium, and runs the test.
  - On failure it uploads the HTML report with its trace and screenshot, kept for 7 days.
  - A 15-minute timeout stops a hung server from holding a runner.

## Why

Before S1.6, every check was a unit or integration test of one layer. Nothing proved that the pages, the Next.js `/api` rewrite, the cookies and the API work together in a real browser. S1.5 showed why that matters: the Back-button problem came from browser caching that no backend test could see. This test makes the M1 journey a gate on every PR before M2 builds on it. [D-014](../../decisions/D-014-engineering-standards-and-frontend-tests.md) already planned "Playwright for user flows".

## How it works

### Data flow

1. `npm run e2e` starts Playwright.
2. Its `webServer` list starts two processes:
   - the API with `dotnet run --no-build` (Development, on port 5100, migrates the database at start per D-021);
   - the built web app with `npm start` (port 3000).
3. Playwright waits for `/health` and the home page before it starts.
4. The browser talks only to port 3000. Next.js rewrites `/api/*` to the API, so cookies stay same-origin, exactly as in production.
5. When the run ends, Playwright stops both processes.

In CI, `CI=true` turns off server reuse, turns on one retry with a trace, and adds the HTML reporter. Locally, a server that is already running gets reused, and `PW_CHROMIUM_PATH` can point at an installed Chromium.

### Key files

| File | Role |
| --- | --- |
| `frontend/e2e/m1-smoke.spec.ts` | The flow, one `test.step` per acceptance step |
| `frontend/playwright.config.ts` | Browser, viewport, retries, `webServer` wiring |
| `.github/workflows/ci.yml` (`e2e` job) | Postgres service, builds, browser install, run, report upload |
| `frontend/vitest.config.mts` | Keeps `e2e/` out of Vitest |

### Domain and safety rules enforced

- **Rule 5 (children never hold real credentials):** the test proves the whole chain in a browser. A child logs in only after a parent is signed in, and logging out doesn't open the parent area.
- **Rule 6 (minimal child data):** the test child has only a nickname, an age band, a colour avatar and a PIN.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Playwright `webServer` starts the API and web | Shell steps in CI that start and poll each server | Same wiring locally and in CI, logs on failure, cleanup is automatic | The servers must be built first. Revisit if start-up gets more complex (Azurite, workers). |
| `next start` | The standalone server (`node .next/standalone/server.js`) that production runs | Asked for in the brief; no copy step for static files | Prints a harmless warning. Move to the standalone server if the two ever behave differently. |
| One flow, one browser, phone size | More flows or browsers | Fast (about 3 s of test time), cheap, and phones are the main target | Add flows when M2 adds Quests. |
| Unique email per run, no cleanup | Reset the database between runs | Simple. CI's database is thrown away anyway. | Local runs leave `smoke-*@example.com` families in the dev database. Harmless, but reset the volume if it gets noisy. |
| `check({ force: true })` on the hidden avatar radio, followed by a `toBeChecked()` check | Clicking the visible label only | The radios are visually hidden behind styled labels, and the follow-up assertion proves the choice took | `force` skips Playwright's "can a user click this" checks, so the test relies on the assertion afterwards |
| Chromium is not cached in CI | Cache the browser folder | Playwright advises against it; the install takes under a minute | Revisit if CI time becomes a problem. |

## Known limitations and follow-ups

- Only Chromium is tested. Safari (iOS) is the more likely phone browser for parents. Adding WebKit is a small follow-up if Ntsika wants it.
- The test runs against a local build, not against staging after deploy. A post-deploy check against staging would be a separate slice.
- The other CI jobs still have no `timeout-minutes`.

## How to try it

1. `docker compose up -d`
2. `dotnet build backend/src/NextGenMinds.Api`
3. `cd frontend`, then `npm run build`
4. `npm run e2e`. Add `--headed` to watch it run.
