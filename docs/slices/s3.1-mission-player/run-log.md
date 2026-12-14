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
