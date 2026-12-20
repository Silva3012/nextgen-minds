# Run log — S5.2 Privacy: export and delete my family

Append-only, newest at the bottom. One entry per step: handoff, QA report, review verdict, decision raised, PR, merge.

---

## 2026-12-18 13:55 — started
- S5.1 merged (PR #33); checkpoint corrected the board. Next `todo` slice: S5.2.
- Ntsika (card): **start now, privacy notice text later**. `/privacy` keeps the placeholder wording, rendered from one content file.
- Ntsika (cards): library originals deleted with the family; delete is immediate (password + DELETE); only anonymous AI cost rows kept. Recorded as [D-031](../../decisions/D-031-family-export-and-delete.md) (Accepted).
- Found while writing the brief: telemetry retention is 30 days (Log Analytics), database backups 7 days, no blob soft delete; blobs are named `{familyId}/…`; one adult per family.

## 2026-12-19 — brief and D-031 approved
- Ntsika: OK on the S5.2 brief and the D-031 wording (no changes). Backend agent still running; frontend starts after its handoff.

## 2026-12-19 — backend handoff
Status done; 914 unit, 435 integration green. Raised 2 decisions (adult cookie after delete → proposed [D-032](../../decisions/D-032-adult-session-recheck.md); confirmation word case) → slice `blocked` for Ntsika. Contract adds 423 `locked_out` on delete (same lockout as sign-in).

```
HANDOFF feature/s5.2-privacy — backend
Status: done
What changed:
- Export: GET /families/me/export streams a ZIP (family.json + every Ready evidence file, blob → zip entry → response); missing blob skipped and listed in missingFiles. Rate limited per IP by new config policy FamilyExports (default 3 per 600 s; high in Development).
- Delete: POST /families/me/delete checks password (same lockout as sign-in) and the word DELETE, deletes blobs under {familyId}/ first, then all rows in one transaction, then signs the adult out and clears child + kid-mode cookies. Reuses the SignIn rate limit.
- Contributor design: three role interfaces in Shared/Privacy (IFamilyDataExporter, IFamilyDataEraser with Order, IFamilyFileEraser for Portfolio only), coordinated by FamilyPrivacyService in Families; no module reads another's tables; IFamilyChildren gained ListNamesAsync; every IgnoreQueryFilters names FamilyId == familyId (5 files added to TenantFilterBypassTests allow-list).
- Storage: IEvidenceStorage gained OpenReadAsync and DeleteByPrefixAsync.
- Worker race: QuestRequestProcessor catches DbUpdateException, rethrows unless the request row is gone; then logs "Quest request {id} no longer exists" and moves on.
- Delete logs only "Family {FamilyId} deleted: {RowCount} rows, {BlobCount} files"; no usage event.
Contract changes: GET /families/me/export → 200 application/zip (Content-Disposition nextgen-minds-family-<yyyy-MM-dd>.zip, Cache-Control no-store), 401, 403, 429. POST /families/me/delete {password, confirmation} → 204; 400 fieldCodes password: password_incorrect, confirmation: confirmation_mismatch (both reported together); 401, 403, 429; 423 code locked_out (5th wrong password locks the account, like sign-in). No checked-in OpenAPI doc; frontend regenerates from the running API; a test asserts both operations and DeleteFamilyRequest in /openapi/v1.json.
Tests: unit for collector, ZIP writer on a forward-only stream, evidence path naming, confirmation word, file name, and a reflection guard (no PIN hash, lock state, blob name, FamilyId or other-family id in exported types). 22 new integration tests (Postgres + Azurite): export A has all of A and nothing of B; missing blob listed; 403 kid mode/child session, 401 no cookie; delete A removes every A row and both blobs, B intact incl. B's copy and rating, AiCallLogs unchanged, library stops offering A's original; same email re-signs up, old sign-in fails; old child/kid-mode cookies refused (never 500); wrong password/word 400 and nothing deleted; lockout 423; trigger-simulated failure between blobs and rows → nothing half-deleted, second delete finishes; retry after files already gone; delete during a generation job leaves no rows, worker survives; logs ids/counts only; OpenAPI; export/delete rate limits. dotnet build 0 warnings; dotnet test 914 unit + 435 integration all passed; dotnet format reports only ENDOFLINE noise from CRLF in the Windows working tree.
Decisions needed:
1. Adult cookie stays valid up to 30 min after delete on other devices (Identity security-stamp check interval, accepted in S1.1). It sees empty lists/404s; a POST like /children hits the FK → 500 ProblemDetails; no data recreated. (a) accept and document; (b) set SecurityStampValidatorOptions.ValidationInterval to ~1 min (or zero), one extra user lookup per interval. Recommends (b).
2. Confirmation word is exact and case-sensitive after trim ("delete" rejected). Case-insensitive instead?
Notes for QA: commit trailers say Opus 5.5 but the agent ran on Sonnet 5.5 (could not rewrite: uncommitted run-log); ZipArchive writes small chunks synchronously, so the export enables AllowSynchronousIO for that response only (check under real Kestrel with a large ZIP; tests use TestServer); evidence files numbered per mission across photo and voice in created order; only Ready evidence exported, Pending blobs still deleted by prefix; tiny race: a Quest inserted between DELETE quests and DELETE requests hits the FK → delete 500 + rollback, retry succeeds; more edge cases: many evidence files, child session in another browser, concurrent double delete, zero children or zero evidence.
```

## 2026-12-19 — decisions
- Ntsika: [D-032](../../decisions/D-032-adult-session-recheck.md) **b)** recheck the sign-in every 1 minute (Accepted). Confirmation word stays exact (DELETE, case-sensitive after trim); the frontend capitalises as typed. Fix the commit trailers (agent commits say Opus; the backend agent ran on Sonnet 5.5).
- Backend asked for the D-032 setting + test; frontend starts after.

## 2026-12-19 — backend follow-up (D-032)
- `Auth:SecurityStampValidationInterval` (default 00:01:00, options + ValidateOnStart) → `SecurityStampValidatorOptions.ValidationInterval`; `AddFamiliesModule` now takes `IConfiguration`. 2 new integration tests drive the test host's TimeProvider past the real 1-minute interval: copied adult cookie → 401 after delete (`POST /children` now 401, was 500) and after sign-out. 914 unit, 437 integration green. Window is now ≤ ~1 minute. Decisions needed: none.
- Frontend delegated with both handoffs.

## 2026-12-19 — frontend handoff
Status done; lint, typecheck, Vitest (28 files, 226 tests) and build green; Playwright not run; not clicked through against the live API. Decisions needed: none. Trailers are Sonnet 5.5.

```
HANDOFF feature/s5.2-privacy — frontend
Status: done
What changed:
- /parent/settings ("Settings" in the parent nav): "Download your family's data" (busy state, "download has started", friendly 429/401/403/other messages, never raw JSON); "Delete your family" lists what is deleted and kept, password + type-DELETE fields (hint, autoCapitalize="characters", spellCheck off, sent as typed), destructive button on the warning token, disabled until both fields are filled.
- features/privacy/deleteFamily.ts maps password_incorrect and confirmation_mismatch to field messages (both together), 423 → "too many wrong passwords, wait 15 minutes", 429 → S5.1 slow-down message, 401/403/other → form messages. 204 clears every TanStack Query cache (useDeleteFamily) and goes to /goodbye.
- /goodbye: public page, everything is gone, link home.
- /privacy renders from features/privacy/privacyNotice.ts via PrivacyNoticeView as text (no markdown library, no dangerouslySetInnerHTML); placeholder wording and CONSENT_VERSION 2026-12-draft kept; new sections: how to download, how to delete, what is kept (anonymous AI cost records, logs up to 30 days, backups up to 7 days).
- TextField gained optional hint and autoCapitalize (hint wired into aria-describedby).
- lib/api/schema.d.ts regenerated from the running API.
Export trade-off: fetch → Blob → temporary link (same as the S5.1 PDF) so 429s and errors stay on Settings with a friendly message; cost: the whole ZIP sits in browser memory until saved. Alternative: plain <a download> streams to disk but loses the messages. Keep for the pilot; revisit if QA sees memory trouble.
Contract gaps: none.
Checks: npm run lint, typecheck, test (28 files, 226 tests), build green. Playwright not run (no e2e mentions Settings). New Vitest: deleteFamily.test.ts, fetchExport.test.ts, DeleteSection.test.tsx.
Decisions needed: none.
Notes for QA: ZIP name nextgen-minds-family-<date>.zip; >3 exports in 10 min → slow-down message; kid mode / child session show the gate, not Settings; many photos for memory. Delete: wrong password, wrong word (incl. lowercase), both; 5 wrong → 423; success → /goodbye and old sign-in fails; Back after delete must not show the old family. /goodbye and /privacy with no session. Settings at 360 px and laptop, 44 px targets. Working tree is CRLF, index LF: a broad prettier --write flips whole files. npm run api:generate fails on Windows (${OPENAPI_URL:-…} shell syntax); used npx openapi-typescript directly.
```
- QA delegated.

## 2026-12-20 — QA report (loop 1): FAIL
- Everything in the brief passes except one backend defect. Checks:
  - live export under real Kestrel: 15 files, 36 MB, streams (working set 181 → 197 MB), 27 s against Azurite
  - zero children and zero evidence
  - rate limit gives 429 with `Retry-After: 600`
  - 401 and 403 for no session, child session and kid mode
  - field codes, lockout 423, three concurrent deletes all 204
  - D-032 copied cookie gives 401 after 65 s
  - /privacy and /goodbye open with no session
  - Settings at 360 and 1280 px with 44 px targets
- Tests added:
  - `frontend/e2e/s5.2-privacy.spec.ts`: 3 tests covering the public pages, download → delete → goodbye (ZIP parsed, JPEG checked) and the 429 message
  - a skipped integration test pinning the defect
  - a seed clock advance that fixes a flake (photo and audio had the same `CreatedAt` after the D-032 tests moved the shared clock)
  - Commits `a5ef562` and `b084627`.
- Results:
  - build: 0 warnings
  - unit: 914 passed
  - integration: 437 passed, 1 skipped (the defect)
  - Vitest: 226 passed
  - Playwright: 21 passed (needs `PW_CHROMIUM_PATH` locally)
- **Defect 1 (backend, medium):** a stale child browser on another device can still call `POST /quest-requests` inside the D-032 window (≤ 1 min after delete). It gets 202, and the worker creates an orphan `QuestRequest` (with the "noticed" text), a `Quest` and a `UsageEvent` for the deleted family. No one can export or delete those rows. Expected: refuse (401 or 404) any child request whose family or child no longer exists. Pinned by `Delete_AStaleChildBrowserInsideTheRecheckWindow_CannotCreateNewRowsForTheDeletedFamily`; remove its Skip when fixed.
- Notes, not defects:
  - The export 429 says "try again in a minute", but `Retry-After` is 600 s (copy reused from S5.1).
  - The rate limiter runs before authorization, so anonymous calls to export use up the per-IP permits.
  - The export holds the whole ZIP in browser memory (as handed off).
- Routed: defect 1 → backend; export 429 wording → frontend (copy only).

## 2026-12-20 — backend fix (QA loop 1, defect 1)
- **Central guard.** `FamilyMustExistInterceptor` is an EF `SaveChangesInterceptor` in Families/Persistence, registered on the one DbContext.
  - On any save that adds an `ITenantOwned` row, it checks with one PK lookup that the family still exists.
  - If the family is gone, it throws `FamilyNoLongerExistsException` and nothing is written.
  - Sign-up is excluded, because the family is created in the same save.
- **HTTP answer.** `FamilyNoLongerExistsHandler` (an `IExceptionHandler`) returns 401 ProblemDetails with `code: family_gone`.
  - 401 was chosen over 404 because the account is gone; it matches the recheck a minute later.
  - A stale `POST /children` now gets 401, not the FK 500.
- **Worker.** `QuestRequestProcessor` also catches the exception and logs "no longer exists".
- **Raw-SQL inserts.** `MissionProgress` and `Reflections` bypass EF, but they need the assignment rows the delete removed, so a stale call gets 404.
- **Residual risk.** A delete committing in the milliseconds between the check and the insert can still leave one orphan. Closing that fully would need per-table FKs to Families, which needs its own decision and migration.
- **Cost.**
  - Saves that add tenant rows pay one PK lookup.
  - Reads, updates and deletes pay nothing.
  - Rejected: a per-request lookup (cross-region round trip on every call) and an in-memory tombstone (not replica-safe).
- **Contract.** Tenant-row writes can return 401 `family_gone`. OpenAPI is unchanged.
- **Tests.**
  - Defect test un-skipped.
  - New: stale adult `POST /children` gets 401 and creates nothing.
  - New: sign-up still saves family + adult together.
  - `QuestRequeueTests` now seeds a real family.
  - Totals: unit 914, integration 440, 0 skipped; build 0 warnings.
- Frontend asked to fix the export 429 wording; QA loop 2 after that.

## 2026-12-20 — frontend fix (QA loop 1, 429 wording)
- **429 wording.** An export 429 reads `Retry-After`: "Please try again in about 10 minutes."
  - The wait is rounded up to whole minutes.
  - If the header is missing or invalid, it falls back to 10 minutes.
  - The S5.1 `slowDownMessage` is unchanged elsewhere.
- **401 `family_gone`.** Already handled: callers branch on status 401 before reading the body. A new test pins this for export.
- **Checks.**
  - Vitest: 229 tests passed.
  - Lint, typecheck and build: clean.
  - Playwright spec updated to expect the new text, not run.
- Commit `84384a3`. Decisions needed: none.
- QA loop 2 delegated.

## 2026-12-20 — QA loop 2 stopped; PR without review
- Ntsika asked to move on with the PR and stop the QA agent. QA loop 2 continues in a cloud session on the pushed branch.
- Of loop 2's unfinished work, I kept the 3 integration tests (evidence link, upload confirm, mid-generation save after delete); the full test run was still going when Ntsika asked to push, and its result is logged below. I dropped its unrun Playwright test.
- Fixed the trailers on QA's two loop 1 commits. They said Opus, but QA runs on Sonnet 5.5.
- Rebased onto origin/develop (#34).
- The Reviewer was not run before the PR. The write-up says so.

## 2026-12-20 — CI fix, full test run, review and QA loop 2 (cloud session)
- **CI fix.** The backend check failed on CA2026 in three new test files (the CI runner's SDK is newer). Changed `JsonDocument.Parse(...).RootElement` to `JsonElement.Parse(...)`. Commit `9258a86`.
- **Full backend run on the PR head.** Build 0 warnings; 914 unit and 443 integration tests passed (includes the 3 loop-2 integration tests).
- **Review: APPROVE.** One should-fix and four nits:
  1. Should-fix: exporters run in DI registration order, and a child section added before the Families exporter calls `AddChild` is dropped. It works today only because Families is registered first. Fix: buffer child sections by id regardless of order, or run the Families exporter first explicitly.
  2. Nit: Portfolio export reads child names and projects through the signed-in user's tenant filter, not the `familyId` argument.
  3. Nit: 423 `locked_out` on delete is not in the brief's contract (it matches sign-in; the frontend handles it).
  4. Nit: stored Quest JSON that fails to parse is exported as `null` with no log.
  5. Nit: the write-up could say at what size a plain link download beats holding the ZIP in memory.
- **QA loop 2: PASS.** Every criterion mapped to a passing test; loop 1's defect (stale browser creating rows) and the 429 wording are both fixed. Lint, typecheck and build clean; Vitest 229 passed; Playwright 21 of 21 passed. No tests added.

## 2026-12-20 — follow-up fix (Reviewer should-fix)
- Branch `fix/export-child-order`. `FamilyExportCollector` now keeps child sections by child id in whatever order the modules call it, and joins them to the child when `family.json` is written. The export no longer depends on Families being registered first.
- Sections for a child that is never listed are still left out, but are counted and logged with the export (ids and counts only). Throwing would cut off a ZIP that is already streaming with a 200.
- Adding the same child twice now throws. Tests: 3 new unit tests and 1 changed. 917 unit tests passed, and 30 FamilyPrivacy integration tests passed.
