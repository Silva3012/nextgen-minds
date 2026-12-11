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
