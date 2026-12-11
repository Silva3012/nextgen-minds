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
