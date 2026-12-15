# S4.2 — Skills and badges

| | |
| --- | --- |
| Milestone | M4 — Portfolio and progress |
| Branch / PR | `feature/s4.2-skills-badges` / see PR |
| User story | As a parent, I look at the photo or voice note from a finished mission and confirm it, so my child's pillar levels grow from real work. As a child, I see my level in each pillar and the badges I've earned. |
| Relevant decisions | [D-029](../../decisions/D-029-skill-levels-and-badges.md), [D-028](../../decisions/D-028-evidence-uploads.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | M3 (S3.1–S3.3). Also carries what was left of S4.1 (Home's "My four pillars" card), which Ntsika folded in on 2026-12-15. |

## What was built

- **User-visible:**
  - **Parent, `/parent/check-work`:** a new "Check work" page with a waiting count in the parent nav, next to Approvals. It lists every finished mission from the family's children that has a photo or voice note and isn't confirmed yet. For each one the parent sees the child, the project, the mission and its pillar, the photos (tap for full size), the voice notes and the reflection, plus one **Confirm** button.
  - **Parent, "My children":** each child tile gets a line with their levels, e.g. "Create Spark · Discover Practise · …".
  - **Child Home (screen 3):** a "My four pillars" card shows each pillar with its level word (Spark, Practise, Strong, Expert), and a "My badges" row shows the newest badges first.
- **Backend:**
  - **Missions:** new read-only public interface `IMissionHistory`. It returns a child's or family's finished missions and finished projects, and finds one mission.
  - **Portfolio:**
    - New table `portfolio.MissionConfirmations`, with a unique index on (AssignmentId, MissionKey). Migration `AddMissionConfirmations`.
    - `SkillLevels` holds the level thresholds.
    - Three `IBadgeRule` classes: `FirstMissionRule`, `QuestStampRule` and `PillarPractiseRule`.
    - Two pure classes: `ProgressBuilder` and `BadgeSnapshot`.
    - Two services: `ProgressService` and `CheckWorkService`.
  - **Families:** `IFamilyChildren.GetProfilesAsync` returns name and avatar.
  - **Endpoints:**
    - `GET /me/progress` (child).
    - `GET /parent/children/{childId}/progress`, `GET /parent/check-work`, `GET /parent/check-work/count` and `POST /parent/check-work/confirm` (adult).
- **Frontend:**
  - `features/portfolio/progress/`: `PillarLevels`, `BadgeRow`, `ChildProgressCards` and `ChildLevelsLine`.
  - `features/portfolio/check-work/`: `CheckWorkView`, `CheckWorkCard`, `EvidenceThumbs` and the `useCheckWork` / `useConfirmMission` hooks.
  - Route `app/(parent)/parent/check-work/page.tsx`, and the parent layout fetches the waiting count.
- **Tests:**
  - **Unit:** the level thresholds (0, 1, 2, 4, 5, 9, 10, 40, and the next level) and every badge rule (none, earned, time earned, the stamp needing evidence on every mission including Show, Show not counting toward levels). Total 744.
  - **Integration (Postgres + Azurite), 13 new:**
    - The confirm flow raises the level.
    - Confirming twice keeps one row.
    - Confirming an unfinished mission gives 409; confirming a Show mission gives 409.
    - Another family's child or mission gives 404.
    - The wrong person (child or parent) on the other's endpoint is refused.
    - Check work lists only unconfirmed missions, and its links work.
    - A sibling's progress is never visible.
    - Finishing a whole Quest earns the stamp.
    - Total 329.
  - **Playwright (`s4.2-skills-badges.spec.ts`):** a child finishes a whole Quest and gets "First mission" and then "Quest stamp". The parent confirms items one by one; the list and the nav count go down to "Nothing to check right now"; Show missions never appear. The child's levels are shown on Home and on My children. Full e2e suite: 12 of 12.

## Why

The plan's M4 says skill levels must be **linked to evidence and confirmed by an adult**. Domain rule 3 says AI never judges or makes the child's work, so an adult has to say "yes, this photo shows the work". Before this slice, finished missions and their evidence had nowhere to go. This slice turns them into progress the child can see. S4.3 (My projects and the PDF) will reuse these same levels and badges.

Levels are per **pillar**, not per AI skill tag (D-029, approved by Ntsika). Pillars are a fixed list of four and match screens 3 and 8. AI skill tags are free text and change from one Quest to the next.

## How it works

### Data flow

```mermaid
sequenceDiagram
    participant P as Parent (Check work)
    participant API as CheckWorkService (Portfolio)
    participant M as IMissionHistory (Missions)
    participant Q as IQuestMissions (Quests)
    participant DB as Postgres
    P->>API: GET /parent/check-work
    API->>M: GetForFamilyAsync()
    M->>DB: finished MissionProgress + assignments (tenant-filtered)
    M->>Q: GetAsync(questId) once per distinct Quest
    API->>DB: confirmations + Ready evidence (portfolio.*)
    API-->>P: unconfirmed, non-Show items + 5-min read links
    P->>API: POST /parent/check-work/confirm
    API->>M: FindAsync(assignmentId, key) → 404 / Show 409 / not finished 409
    API->>DB: INSERT MissionConfirmation (unique index guards double taps)
```

**Child Home.**
1. The server page calls `GET /me/progress` at the same time as the current project, using `Promise.all`.
2. `ProgressService` builds one `BadgeSnapshot` (finished missions, finished projects, missions with Ready evidence, and confirmations), then hands it to `ProgressBuilder`.
3. `ProgressBuilder` counts confirmations per pillar and passes them through `SkillLevels`.
4. It then asks every registered `IBadgeRule` for the badges that snapshot earns.
5. Nothing about badges is stored. Each badge's time comes from the fact that earned it.
6. If the call fails, Home hides the two cards and still shows the rest.

**Confirm.**
1. The mission must exist in this family; otherwise 404.
2. It must not be the Show mission; otherwise 409 `not_a_pillar_mission`.
3. It must be finished with Ready evidence; otherwise 409 `mission_not_finished`.
4. If it is already confirmed, the answer is 204.
5. Otherwise the confirmation row is inserted. It stores the pillar at confirm time, so levels never depend on the Quest staying readable.
6. If two taps race, the unique index keeps one row. The losing insert is caught only for that index's unique-violation error and answers 204 as well.

### Key files

| File | Role |
| --- | --- |
| `Modules/Missions/IMissionHistory.cs`, `History/MissionHistoryReader.cs` | Missions' read-only view of finished work for other modules |
| `Modules/Portfolio/Progress/SkillLevels.cs` | The only place the thresholds live: 0–1 Spark, 2–4 Practise, 5–9 Strong, 10+ Expert |
| `Modules/Portfolio/Progress/IBadgeRule.cs`, `Badges/*` | One class per badge, pure functions of a snapshot |
| `Modules/Portfolio/Progress/ProgressBuilder.cs` | Levels plus badges from a snapshot (unit-tested without a DB) |
| `Modules/Portfolio/CheckWork/CheckWorkService.cs` | The Check work list, the waiting count and confirm |
| `frontend/features/portfolio/progress/components/PillarLevels.tsx` | The screen 3 "My four pillars" card |
| `frontend/features/portfolio/check-work/components/CheckWorkCard.tsx` | One mission to check, with its evidence and Confirm |

### Domain and safety rules enforced

- **Rule 1 (four pillars):** levels exist only for Create, Discover, Engineer and Build, always all four and in a fixed order. The Show mission can't be confirmed for a level (409). The Quest stamp needs evidence on **every** mission, all four pillars plus Show, which matches "A Quest is only complete with evidence from all four pillars". Covered by `QuestStampRule` tests and an integration test.
- **Rule 3 (AI never does the child's work):** no AI here. Levels move only when an adult confirms.
- **Rule 6 (minimal child data):** the parent sees the evidence through 5-minute read links. Links and reflection text are never logged; only ids are.
- **Tenancy:** `MissionConfirmation` is `ITenantOwned`. Progress queries filter on `ChildId`. A child of another family gives 404. Child sessions get 403 on parent endpoints, and adult sessions are refused on `/me/progress`. All of this is tested.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Badges derived on read | An awards table written by events when a mission finishes | No events between modules (Missions never knows Portfolio), a new badge is a new class, and a rule fix applies backwards | No "you got a new badge!" moment, because nothing records what the child has seen. Add a seen-state table when we want that celebration. |
| Levels per pillar (D-029) | Per AI skill tag | A stable list of four that matches the designs | Less detail. Revisit with a curated skill list. |
| Pillar stored on the confirmation | Look it up from the Quest every time | Levels survive a Quest that can't be read | A small copy of data. |
| Separate `/parent/check-work/count` called in the parent layout | Count from the list | The layout doesn't fetch up to 50 items with signed links on every page | The parent layout now makes two count calls per load (Approvals and Check work). |
| One progress call per child on "My children" | A family-wide endpoint | Simplest, and reuses the child progress endpoint | Fine for up to 6 children. Add a family call if it ever feels slow. |
| The Check work list reloads every 4 minutes | Fetch a fresh link when a photo is opened | Links last 5 minutes (D-028); a timed reload keeps them valid with no new endpoint | A small background request while the page is open. |

## Known limitations and follow-ups

- **The count gets heavier over time.** The Check work count reads the family's whole finished history and makes one `IQuestMissions` call per distinct Quest on every parent page load. That's fine now, but it grows with each finished project. Later we could limit the history to unconfirmed work, or batch `IQuestMissions` into one call.
- **No undo.** A parent can't un-confirm or reject work. A "not yet" option could come later.
- **Some design badges are missing.** Badges that need someone to judge the work ("First Profit", "Fair Tester", "Version 2" on screen 8) are not built.
- **No celebration** when a badge is earned (see trade-offs).
- **The race path isn't tested.** The integration test confirms twice in a row, so it doesn't run the concurrent unique-violation path.
- **Nav placement.** `ParentNavLinks` still lives in `features/approvals`. It would fit better in `features/families` in a later tidy-up.

## How to try it

1. On staging, sign in as a parent, add a child, have the child make a project, and approve it.
2. As the child, finish a mission with a photo. Home shows "First mission", and all four pillars read Spark.
3. Sign out of the child and sign in as the parent. Open **Check work** (the nav shows "1 to check"), look at the photo and press **Confirm**.
4. Confirm a second mission in the same pillar, for example on a second project. That pillar now reads **Practise** on the child's Home and on My children, and the "<Pillar>: Practise" badge appears.
