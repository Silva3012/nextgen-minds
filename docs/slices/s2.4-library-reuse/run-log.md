# Run log — S2.4 Reuse approved Quests from the library

Append-only, newest at the bottom.

---

## 2026-12-11 — slice started
PR #25 (S2.3) merged. Ntsika chose one 9-12 library pool (D-026, card). Branch from `develop`.

## 2026-12-11 — backend handoff (done)
- `Modules/Quests/Library/`: `QuestLibrary` (only cross-family read, `IgnoreQueryFilters` + explicit predicates, no ids out), `QuestLibraryService` (match, use), thin endpoints (Child policy).
- `POST /quest-library/match` (body = `/quest-requests` body) → 200 offer `{libraryQuestId,title,interests,sessions,minutesPerSession,missionCount}` | 204 none (also when noticed text) | 400 | 401.
- `POST /quest-library/{id}/use` `{interests,sessions,minutesPerSession}` → 201 `{questId}` | 404 `library_quest_not_found` | 409 `library_quest_invalid` | 429 `daily_limit_reached`.
- Copy = Ready `QuestRequestRecord` + Draft `StoredQuest` (`LibrarySourceQuestId`) in one SaveChanges; validator re-run; no AI call; monthly cap doesn't apply, daily limit does.
- Differs from brief: added `StoredQuest.ApprovedAt` (stamped by ApprovalService) for "newest approval"; unique filtered index (ChildId, LibrarySourceQuestId) against double taps; request status `Ready` (no `Done`). Migration `AddQuestLibraryCopies`.
- 506 unit + 227 integration green; 0 warnings; format clean.

## 2026-12-11 — frontend handoff (done)
- `/projects/new`: submit without noticed text calls match first; 200 → offer card ("A project like this already exists. Try it or make a new one.", title, interests, missions, sessions, minutes; Try it / Make a new one); 204 or other non-400/401 failures → today's flow.
- Try it → use → `/projects/{questId}`; 404/409 fall back to today's flow; 429 shows the daily-limit message. Logic in `useNewProjectFlow` (TanStack mutations).
- e2e: new `s2.4-library-reuse.spec.ts` (families A/B/C); shared `e2e/helpers.ts` with `generateNewProject` (presses Make a new one if offered) used by all specs.
- Lint, typecheck, format, build clean; Vitest 119; e2e 5/5 (twice).

## 2026-12-11 — QA (PASS)
- All acceptance criteria pass; no defects. Added: copy still needs this family's parent (and the original family can't approve it); an approved copy is never offered to a third child; `TenantFilterBypassTests` guards `IgnoreQueryFilters` to QuestLibrary + the two background-job files.
- 507 unit + 229 integration; Vitest 119; e2e 5/5 on 4 of 5 full runs (one unexplained failure in "family B sees the offer" on the first, cold run; did not reproduce).

## 2026-12-11 — review (CHANGES REQUESTED)
- Blockers: debug screenshots to /tmp in the s2.4 e2e spec; library offer copied into `useState` in `useNewProjectFlow`.
- Taking minors: deterministic `generateNewProject` (wait for the match response), wait-then-fail in `fillNewProject`, `test.slow()` / serial split instead of 120 s, offer branch out of `NewProjectForm`; backend shared daily-limit counter, constraint-name check on the unique violation, ApprovedAt backfill.

## 2026-12-11 — fixes and re-review (APPROVE)
- Frontend: offer derived from the match mutation (`match.data`/`variables`/`reset`), `NewProjectOffer` split out, debug screenshots removed, deterministic `generateNewProject`, `fillNewProject` waits and fails clearly, `test.slow()`. e2e 5/5 twice.
- Backend: shared `DailyRequestLimit`; unique-violation catch narrowed to the library-copy index; ApprovedAt backfill in the migration. 507 unit + 229 integration.
- Re-review: APPROVE. One integration run of four failed once (test not identified); watch CI.
- Write-up added.
