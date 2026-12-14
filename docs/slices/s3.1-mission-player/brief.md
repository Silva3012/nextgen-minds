# Brief — S3.1 Child works through missions

| | |
| --- | --- |
| Branch | `feature/s3.1-mission-player` |
| Milestone | M3 — Doing the missions |
| Depends on | M2 (S2.3 creates `QuestAssignment` on approval) |
| Relevant decisions | [D-023](../../decisions/D-023-quest-storage.md), [D-027](../../decisions/D-027-coach-questions-in-quest.md) |
| Design screens | 7 — Mission player (`docs/design/screens/07-mission-player.html`), 3 — Home ("Current project" card). Out of scope here: the coach card (S3.3), "Show what you made" photo/voice/reflection (S3.2), "My four pillars" and "See my portfolio" (M4), "My projects" nav (S4.3). |

**User story:** As a child, I open my approved project, follow each mission's steps (I can have them read aloud), finish the missions one by one, and see from Home where I'm up to.

## Acceptance criteria
- **Start:** the child's project page for an **Approved** Quest shows **Start missions** (replacing "You can start soon.") and opens the mission player for that Quest's assignment.
- **Mission player** (`/missions/{assignmentId}` or similar; explain the choice): header "<title> · Mission N of M" and **Save and exit** (back to Home). Shows the current mission: pillar tag, title, steps (numbered), the evidence prompt as plain text (S3.2 adds the upload), minutes, and **Finish mission**.
  - **Listen to the steps** reads the title and steps aloud with the browser's built-in speech (`speechSynthesis`, no package). Stop/restart works; hidden when the browser has no speech support.
  - A progress strip shows each mission's pillar with done / now / next (screen 3 style).
- **Order:** missions are done in the Quest's `order`; only the next unfinished mission can be finished; the Show mission is last. Finishing a later one → 409 `mission_locked`. Finishing an already finished one is idempotent (204), so a double tap is harmless.
- After the last mission, the assignment becomes **Completed** and the player shows a short "You finished <title>!" with a link Home. (S3.2 will add "needs evidence" to Finish; S4 adds portfolio.)
- **Home:** when the child has an Active assignment, a **Current project** card shows interests, title, "Mission N of M · <mission title>", the pillar strip and **Continue mission**; plus **Start a new project** stays. With several active, show the most recently worked on (latest progress, else newest assignment). With none, today's Home.
- **Access:** Child policy. Only the child the assignment belongs to (another child in the family, another family → 404). Adults/kid-mode rules as for other child endpoints.

## Backend part
- **Missions module** owns progress: `missions.MissionProgress` (Id, FamilyId (ITenantOwned), AssignmentId, MissionKey, CompletedAt; unique (AssignmentId, MissionKey)); `QuestAssignment.Status` gains `Completed` (+ `CompletedAt`). One migration.
- Mission content lives in Quests: add a small Quests public interface (e.g. `IQuestMissions.GetAsync(questId)` → title, interests, missions with key/order/pillar/title/steps/evidencePrompt/minutes). Missions must not query `quests.*` tables (module rule).
- Endpoints (Child policy; names may change if explained):
  - `GET /assignments/current` → the Home card data or 204.
  - `GET /assignments/by-quest/{questId}` → `{ assignmentId }` or 404 (for the Start button) — or put `assignmentId` on the child's quest view; choose the simpler and explain.
  - `GET /assignments/{id}` → `{ assignmentId, questId, title, interests, status, missions[{ key, order, pillar, title, steps, evidencePrompt, minutes, state: done|now|next }] }`.
  - `POST /assignments/{id}/missions/{key}/complete` → 204 | 404 | 409 `mission_locked` | 409 `assignment_completed` (if already finished overall; or make it idempotent — explain).
- Finishing: insert progress if it is the next one (guard with the unique index + the order check in one transaction); when all are done, set the assignment Completed in the same transaction.
- Logging: ids only.

## Frontend part
- Regenerate the client.
- New feature folder `features/missions/` (components, hooks, api) mirroring the backend module.
- Mission player page; `useSpeech` hook (unit-tested where sensible); Finish mission mutation → next mission / finished state; 409 → refetch.
- Home Current project card (server-fetched; failure → today's Home, never broken).
- Project page: Approved → **Start missions** link.
- 44 px targets, tokens only, child copy, loading/error states.

## Tests
- Integration: assignment view states; finish in order; out-of-order 409; double finish idempotent; last finish completes the assignment; current-assignment choice; another child / another family 404; adult 403/401.
- Vitest: progress/state helpers, speech hook basics.
- e2e: approved project → Start missions → finish all missions (Fake samples have 5–6) → finished screen → Home shows no current project (or the next one). Extend or add a spec; keep existing specs green.

## Out of scope
Evidence (S3.2), coach card (S3.3), parent progress view, portfolio/skills (M4), step-level check-offs.
