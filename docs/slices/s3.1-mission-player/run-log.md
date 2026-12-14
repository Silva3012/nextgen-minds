# Run log — S3.1 Child works through missions

Append-only, newest at the bottom.

---

## 2026-12-14 — slice started
M2 signed off (Ntsika, 2026-12-14). M3 plan approved by card with coach questions in the Quest (D-027) and Azure.Storage.Blobs approved for S3.2. Branch from `develop`.

## 2026-12-14 — backend handoff (done)
- Missions: `missions.MissionProgress` (unique AssignmentId+MissionKey), `AssignmentStatus.Completed` + `CompletedAt`. Quests public `IQuestMissions.GetAsync` (Missions never reads `quests.*`). `MissionPlayerService`, `AssignmentEndpoints` (Child policy), pure `MissionStates.Compute`.
- `GET /assignments/current` → AssignmentView | 204 (latest progress, else newest; unreadable Quest skipped). `GET /assignments/by-quest/{questId}` → `{assignmentId}` | 404. `GET /assignments/{id}` → `{assignmentId,questId,title,interests,status,missions[{key,order,pillar,title,steps,evidencePrompt,minutes,state}]}`; states `Done|Now|Next` (PascalCase like other enums). `POST /assignments/{id}/missions/{key}/complete` → 204 (idempotent, incl. after Completed) | 404 `assignment_not_found`/`mission_not_found` | 409 `mission_locked`.
- Finish: one transaction, order check, `INSERT … ON CONFLICT DO NOTHING`, last one completes the assignment.
- Migration `AddMissionProgress`. 513 unit + 246 integration; 0 warnings; format clean.

## 2026-12-14 — frontend handoff (done)
- `features/missions/` (missionView helpers, useSpeech on `speechSynthesis`, MissionPlayer, ListenButton, StartMissionsButton, CurrentProjectCard). Route `/missions/[assignmentId]` (child-app group).
- Player: header + progress bar + Save and exit; pillar tag, title, Listen to the steps, numbered steps; side panel with evidence prompt, minutes, Finish mission; pillar strip; finished screen. Every outcome refetches.
- Home: server-fetched Current project card (failure/204 → today's Home). Project page: Approved → Start missions (note now "Your parent said yes!").
- Lint, typecheck, format, build clean; Vitest 132; e2e 6/6 (new `s3.1-mission-player.spec.ts`).

## 2026-12-14 — QA (PASS)
- All criteria pass; no defects. Added: `MissionsModuleBoundaryTests` (Missions never reads `quests.*`), `s3.1-mission-player-extras.spec.ts` (double tap, reload after finish, bad id, 44 px targets, stubbed read-aloud), `getCurrentAssignment.test.ts` (Home never breaks).
- 515 unit + 246 integration; Vitest 136; e2e 8/8.

## 2026-12-14 — review (APPROVE) and write-up
- Reviewer: APPROVE, no blockers. Taken: `MissionKey` as `text` (AI keys have no schema max yet); Try again button styles; stale Finish error hidden; e2e helpers `childLogsIn`/`parentApprovesFirst`; sleep replaced by awaiting `/complete` responses. Left: `CompleteAsync` returns an unused Guid; `Pillar` shared from Quests model.
- Write-up added.
