# S3.1 — Child works through missions

| | |
| --- | --- |
| Milestone | M3 — Doing the missions |
| Branch / PR | `feature/s3.1-mission-player` / #27 |
| User story | As a child, I open my approved project, follow each mission's steps (I can have them read aloud), finish the missions one by one, and see from Home where I'm up to. |
| Relevant decisions | [D-023](../../decisions/D-023-quest-storage.md), [D-027](../../decisions/D-027-coach-questions-in-quest.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | M2 (S2.3 creates the assignment on approval) |

## What was built

- **User-visible:**
  - On an approved project, the child presses **Start missions**.
  - The **mission player** (`/missions/{assignmentId}`, design screen 7) shows:
    - "<title> · Mission N of M", a progress bar and **Save and exit**;
    - the current mission's pillar, title and numbered steps, with **Listen to the steps** (read aloud by the browser);
    - the evidence prompt and minutes;
    - **Finish mission**, and a done/now/next pillar strip.
  - Missions go in order, Show last. After the last one the player shows "You finished <title>!".
  - **Home** shows a **Current project** card (screen 3): interests, title, "Mission N of M · <mission>", the strip and **Continue mission**.
- **Backend:**
  - **Missions module:**
    - `missions.MissionProgress`, with a unique index on (AssignmentId, MissionKey).
    - The assignment gains `Completed` and `CompletedAt`.
    - `MissionPlayerService`, `AssignmentEndpoints` (Child policy) and pure `MissionStates.Compute`.
  - **Quests:** the public interface `IQuestMissions.GetAsync`, so Missions never reads `quests.*`.
  - **Endpoints:**
    - `GET /assignments/current` (204 when none)
    - `GET /assignments/by-quest/{questId}`
    - `GET /assignments/{id}`
    - `POST /assignments/{id}/missions/{key}/complete` returns 204 (idempotent), 404 `assignment_not_found` or `mission_not_found`, or 409 `mission_locked`.
  - Migration `AddMissionProgress`.
- **Frontend:**
  - `features/missions/`: `missionView` helpers, the `useSpeech` hook, and the `MissionPlayer`, `ListenButton`, `StartMissionsButton`, `CurrentProjectCard` and `PlayerMessage` components.
  - The server-side `getCurrentAssignment` returns null on any failure.
- **Tests:**
  - Integration (17):
    - view and states, finishing in order, out of order gives 409 with nothing saved;
    - unknown key gives 404;
    - double and 4-way parallel finish is recorded once;
    - the last finish completes the assignment;
    - the current-assignment choice;
    - another child or family gets 404, an adult or nobody gets 401.
  - Unit: `MissionStatesTests`, plus `MissionsModuleBoundaryTests`, which fails if Missions reads quest tables.
  - Vitest:
    - the view helpers;
    - `useSpeech` (speak, stop, restart, stale end event, cancel on unmount);
    - `getCurrentAssignment` (Home never breaks).
  - Playwright:
    - `s3.1-mission-player.spec.ts`: approve, start, finish one, Home shows Mission 2, finish all, finished screen, Home is clear.
    - `s3.1-mission-player-extras.spec.ts`: double tap, reload after the end, bad id, 44 px targets, read-aloud with a stubbed speech engine, and hidden when unsupported.
  - Final counts: 515 unit, 246 integration, 136 Vitest, 8 e2e.

## Why

M2 ends with an approved Quest and an assignment, but a child could not do anything with it. This slice is the core of the product: following the missions through the four pillars to the Show. It comes before evidence (S3.2) and the coach question (S3.3) because both attach to a mission in the player.

## How it works

### Data flow

```mermaid
sequenceDiagram
    participant C as Child (browser)
    participant API as /assignments endpoints
    participant S as MissionPlayerService (Missions)
    participant Q as IQuestMissions (Quests)
    participant DB as PostgreSQL
    C->>API: GET /assignments/{id}
    API->>S: GetAsync (tenant filter + ChildId)
    S->>Q: GetAsync(questId)
    Q->>DB: read stored Quest JSON
    S->>DB: MissionProgress for the assignment
    S-->>C: view with Done/Now/Next per mission
    C->>API: POST /assignments/{id}/missions/{key}/complete
    API->>S: CompleteAsync
    S->>DB: BEGIN; order check; INSERT … ON CONFLICT DO NOTHING
    alt that was the last mission
        S->>DB: UPDATE assignment SET Status=Completed
    end
    S->>DB: COMMIT
    S-->>C: 204 → refetch
```

1. **Start.** The project page asks `GET /assignments/by-quest/{questId}` and routes to `/missions/{assignmentId}`. A separate endpoint keeps the Quest view and the Quests → Missions dependency unchanged.
2. **View.** `MissionPlayerService` loads the child's own assignment (tenant filter plus a `ChildId` check, so anyone else gets 404). It asks Quests for the mission content through `IQuestMissions`, reads progress, and `MissionStates.Compute` marks each mission Done, Now or Next.
3. **Finish.** In one transaction it checks that the key exists and that every earlier mission is done (otherwise 409 `mission_locked`). It then inserts progress with `ON CONFLICT DO NOTHING` (parameterised). If the insert completed the set, it marks the assignment Completed. A parallel second tap waits on the unique index, inserts nothing and still gets 204.
4. **Home.** The Server Component calls `/assignments/current`. The service picks the Active assignment with the latest finished mission, or else the newest, and skips any whose Quest can't be read. Any failure means no card, so Home never breaks.
5. **Read-aloud.** `useSpeech` wraps `speechSynthesis`. It detects support through `useSyncExternalStore`, toggles Listen and Stop, and cancels speech on unmount or when the mission changes. No package and no cost.

### Key files

| File | Role |
| --- | --- |
| `backend/src/NextGenMinds.Api/Modules/Missions/Player/MissionPlayerService.cs` | View, current, finish (transaction, order, completion) |
| `backend/src/NextGenMinds.Api/Modules/Missions/Player/MissionStates.cs` | Pure Done/Now/Next |
| `backend/src/NextGenMinds.Api/Modules/Quests/QuestMissions.cs` | Quests' public read of mission content |
| `backend/src/NextGenMinds.Api/Shared/Persistence/Migrations/20261214123457_AddMissionProgress.cs` | Progress table, CompletedAt |
| `backend/tests/NextGenMinds.IntegrationTests/Missions/AssignmentEndpointTests.cs` | Behaviour, races, access |
| `frontend/features/missions/components/MissionPlayer.tsx` | The player |
| `frontend/features/missions/hooks/useSpeech.ts` | Read-aloud |
| `frontend/features/missions/components/CurrentProjectCard.tsx` | Home card |

### Domain and safety rules enforced

- **Rule 4:** a child can only start a Quest that has an assignment, and an assignment exists only after a parent's approval. Mission text comes only from the stored, approved Quest and is rendered as text.
- **Rule 5:** Child policy only; another child or family gets 404.
- **Module rules:** Missions talks to Quests only through `IQuestMissions` (enforced by a unit test).
- **Logging:** ids only. No AI calls in this slice.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Strict order, Show last | Free order | The plan says "in order", and the Show needs the work done first | Children can't skip a mission they're stuck on; revisit with pilot feedback |
| Idempotent finish (204 on repeat) | 409 on repeat | A double tap is never an error | None |
| `ON CONFLICT DO NOTHING` in a transaction | Catch the unique-violation exception | The transaction stays usable, and a waiting second tap simply succeeds | Raw SQL (parameterised) |
| A separate `by-quest` lookup | `assignmentId` on the Quest view | Quests doesn't depend on Missions | One extra request on the project page |
| Browser `speechSynthesis` | Generated audio | Free, offline, no package | The voice varies by device |
| Full `AssignmentView` reused for Home | A slim Home DTO | One shape, less code | Slightly larger payload |
| `MissionKey` as `text` (reviewer) | `varchar(100)` | AI-written keys have no schema maximum yet | S3.3 adds a schema limit |

## Known limitations and follow-ups

- **Finish needs no evidence yet.** S3.2 makes Finish require a photo or voice note.
- **No coach question yet.** S3.3 adds it.
- **No step check-offs.** Only whole missions are saved.
- **No parent progress view.** Parents see the evidence in M4.
- **A fast double tap sends two finish requests.** The second lands before React disables the button. The server records it once, and the e2e test checks that.

## How to try it

1. Run `docker compose up -d`, the API and the web app (the Fake generator).
2. As the child, make a project and send it. As the parent, approve it.
3. As the child, open the project and press **Start missions**. Try **Listen to the steps**, finish a mission, then **Save and exit**. Home shows "Mission 2 of N".
4. Finish all the missions to see "You finished …!".
