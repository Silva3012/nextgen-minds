# Run log — S2.1 Child asks for a Quest

Append-only, newest at the bottom.

---

## 2026-12-11 — slice started
M2 plan approved by Ntsika (decision card, "Go, as recommended"): 5 requests/child/day + monthly US$ cap (D-024), interest screening and `AiCallLog` table in S2.1, S2.4 reuses only picked-interest Quests (D-025), Quest storage as versioned `jsonb` (D-023). M1 signed off by Ntsika 2026-12-11 (tag `m1-done` is Ntsika's to add).

## 2026-12-11 — backend handoff (done)
- Insights module: `insights.AiCallLogs`, `DbAiCallLogger` (scope per call), `IAiSpendReader` for the monthly cap. `IAiCallLogger` is now async; evals still run without a database.
- Quests: `QuestRequestRecord` (`quests.QuestRequests`), `StoredQuest` (`quests.Quests`, jsonb + `SchemaVersion`, status `Draft`). Migration `AddQuestRequestsAndAiCallLogs`.
- `POST /quest-requests` (Child) → 202 `{id}` | 400 (`fieldCodes`: interests_required/too_many/unknown, noticed_too_long/not_allowed, sessions_out_of_range, minutes_out_of_range) | 401 | 429 (`daily_limit_reached`, `monthly_cap_reached`). `GET /quest-requests/{id}` → `{id, status, questId?, failureMessage?}` | 404 `quest_request_not_found`.
- Interest keys football, music, animals, food, fashion, gaming, space, nature; prompt gets display words + noticed text; never child name/id. Bounds: sessions 3–10, minutes 15–90, noticed ≤ 100 chars (defaults 6 × 45).
- Worker: `Channel<Guid>` + `QuestGenerationWorker`, scope per job, no worker retry (pipeline's 3 attempts only), unexpected error → Failed `generation.unexpected`, requeue Queued/Generating on start.
- `Ai:Provider` = Anthropic | Fake; Fake in all of Development (throws outside Development).
- Infra: `anthropic-api-key` Key Vault secret → `Ai__Anthropic__ApiKey`; `Ai__Provider=Anthropic`; `QuestLimits__MonthlyCostCapUsd=5`. Staging deploy needs the secret to exist first (Ntsika sets it).
- 462 unit + 158 integration green; build 0 warnings; format clean; Bicep builds.

## 2026-12-11 — frontend handoff (done)
- Routes in new group `app/(child-app)/` (layout redirects to `/login/child` without a child session): `/projects/new` (screen 4) and `/projects/new/[requestId]` (status; S2.2 builds the review here).
- `features/quests/`: `interests.ts`, `requestProblems.ts` (fieldCodes/429 → kind copy), `questRequestStatus.ts`, `useCreateQuestRequest`, `useQuestRequestStatus` (1.5 s polling, stops on Ready/Failed/404/401); components InterestPicker, TimeChoice, NewProjectForm, RequestStatus, MakingProgress (reduced-motion safe).
- Child nav gains "New project"; one new colour token `--color-selected` (pressed chip, from screen 4).
- e2e smoke flow now also requests a project (fake generator) and sees it ready.
- lint, typecheck, build, format clean; Vitest 78; e2e 1 passed (11 s). Hand check at 390/1280 px. Failed and 429 views covered by unit tests only.

## 2026-12-11 — QA (PASS, round 1)
- All criteria checked at 390/1280 px: full flow to Ready; blocked noticed text refused with no rows written; 6th request 429 (sibling unaffected); monthly cap 429 from seeded `AiCallLogs` (last month ignored); Failed view via a bogus Anthropic key (`generation.providerFailed`, 3 logged calls, no reasons shown); Queued/Generating rows picked up on restart; cross-child/cross-family 404; rule-8 columns only.
- Added `frontend/e2e/s2.1-request-quest.spec.ts` (blocked word, 5 Ready, kind daily-limit message). e2e 2 passed (13 s). Backend 462 unit + 158 integration; all frontend checks clean.
- Notes: stored Quest `AgeBand` is "9-12" for a 9-10 child (pipeline default; matters for S2.4 matching). Favicon/manifest 404 (pre-existing, outside the slice).

## 2026-12-11 — review: APPROVE
- No blockers. Taken now: AI log write ignores shutdown cancellation; D-019 comment on the read-then-save claim; Error log when requeue gives up; deadline on a polling loop in a test. Affected tests re-run: 377 unit + 46 integration green, format clean.
- Recorded in the write-up: non-atomic daily count, cap ignores queued jobs, key rotation needs a redeploy, age-band decision for S2.4, suggested personal-details screen for noticed text.
- Write-up added. PR next.
