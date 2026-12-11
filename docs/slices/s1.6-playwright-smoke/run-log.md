# Run log — S1.6 Playwright smoke test

Append-only, newest at the bottom.

---

## 2026-12-11 — slice started
S1.5 merged (PR #21). Branch from `develop`. One part (frontend + CI), done by the frontend agent.

## 2026-12-11 — frontend + CI handoff (done)
- `@playwright/test` 1.66.0 (exact), `npm run e2e`; `playwright.config.ts` (Chromium, 390×844, retries 0 local / 1 CI, trace on first retry, screenshot on failure) with a `webServer` array that starts the API (`dotnet run --no-build`, Development, migrates at start) and `next start`, polling `/health` and `:3000`.
- `e2e/m1-smoke.spec.ts`: one test, seven `test.step`s matching the brief. Role/label/text selectors; unique email per run; PIN 2580.
- Vitest excludes `e2e/**`; ESLint/Prettier ignore the report folders. Local browser via optional `PW_CHROMIUM_PATH`.
- CI job `e2e`: Postgres 17 service, build API + web, `playwright install --with-deps chromium`, run; report uploaded on failure. No Azurite (API doesn't need it at start).
- Local run: 1 passed (~3 s test, ~9 s with servers). lint, typecheck, Vitest, format, build green. CI job not yet run.
- QA folded in: the spec is the slice's test; the first CI run on the branch is the check.

## 2026-12-11 — CI check and review: APPROVE
- Dispatched CI on the branch (run 48720845496): backend, frontend, api-client, e2e all green.
- Reviewer APPROVE. Non-blocking taken: `toBeChecked()` after each hidden-radio pick with a comment; child list named "Your children" and selected by name; `timeout-minutes: 15` on the e2e job. Re-ran locally: e2e 1 passed, Vitest 61, lint/typecheck/format/build green.
- Write-up added. PR next.
