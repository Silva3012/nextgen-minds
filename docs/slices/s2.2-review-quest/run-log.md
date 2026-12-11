# Run log — S2.2 Child reviews the Quest and sends it to a parent

Append-only, newest at the bottom.

---

## 2026-12-11 — slice started
Ntsika asked why a ready project doesn't show yet: that's this slice. Branched from `feature/s2.1-request-quest` while PR #23 waits for the staging key and merge.

## 2026-12-11 — backend handoff (done)
- `QuestStatus` gains `AwaitingApproval`, `Replaced` (string column, no migration); enums serialise as names.
- `Modules/Quests/Review/`: `GET /quests/{id}` → `QuestView` (display words of picked interests + `hasNoticedText`; typed text never returned) | 404 `quest_not_found`; `POST /quests/{id}/send` → 204 | 409 `quest_not_draft`; `POST /quests/{id}/regenerate` → 202 `{id}` | 409 | 429. All Child policy.
- Regenerate shares `QuestRequestService` validation and limits; new request + old Quest → Replaced in one transaction with a `Status = Draft` predicate. Send is a conditional ExecuteUpdate (concurrent sends: one 204).
- 202 body field stays `id` (same DTO as `POST /quest-requests`): accepted by the Orchestrator.
- 472 unit + 173 integration green; build 0 warnings; format clean.

## 2026-12-11 — frontend handoff (done)
- Status page redirects (replace) to `/projects/{questId}` on Ready. New `/projects/[questId]` (screen 5): header with interests (+ "and something you noticed"), title, driving question, missions with pillar tags (Show in accent), side panel (You'll need + about R…, Adult helps with, Time) stacking on phones.
- Draft: "Send to my parent" / "Give me a new idea"; AwaitingApproval and Replaced show kind states, no buttons. 409/404 refetch; 429 shows the title; 401 → `/login/child`.
- `questView.ts`, `reviewProblems.ts`, `useQuest`, `useReviewQuest`; components QuestReview, MissionList, QuestSidePanel, QuestActions.
- e2e smoke now reaches the project page, checks all five tags, sends to parent. lint, typecheck, build, format clean; Vitest 93; e2e 2 passed.

## 2026-12-11 — QA (PASS, round 1)
- Rebased on develop after S2.1 merged (PR #23).
- All criteria at 390/1280 px: Ready → project page; screen-5 content and panel stacking; send (second tab and stale Replaced tab handled kindly; DB AwaitingApproval); regenerate (old Replaced, same inputs, counts toward the daily limit, 6th refused kindly with Quest still Draft); `hasNoticedText` without echoing the text; cross-child/family/random → not found; adult 401/redirect; no buttons on Replaced/AwaitingApproval; an HTML title injected via psql renders as text; 44 px targets; no overflow.
- Added `frontend/e2e/s2.2-review-quest.spec.ts` (regenerate, Replaced page, second-tab send). 472 unit + 173 integration; e2e 3 passed; all frontend checks clean.

## 2026-12-11 — review: APPROVE
- No blockers. Taken now: header joins interests with " + " like the design; buttons stay disabled after a new idea is accepted; blank line removed; RUN_LOG order fixed. Vitest 93, format clean.
- Recorded in the write-up: parser version from JSON (use the column when v2 lands), `show.audience/format` kept for S2.3, daily-count race, test SQL interpolation.
- Write-up added. PR next.

## 2026-12-11 — fake generator variety (Ntsika's request, same PR)
- Ntsika saw every local project as a juice stall: that's the Development-only fake. Now 4 hand-written samples (Juice Lab, Goal Machine, Bird Café, Mars Rover Lab), chosen by keyword match on the interests, else a stable FNV-1a hash (no randomness, tests repeatable). Every sample has an allergy note and passes the real validator for 3×15, 6×45, 10×90, 4×31 with a food word in the request.
- 497 unit + 175 integration (twice, green; one earlier unconfirmed flake in `ChildSessionEndpointTests.Logs_*` did not reproduce).
