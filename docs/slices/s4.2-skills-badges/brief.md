# Brief — S4.2 Skills and badges

| | |
| --- | --- |
| Branch | `feature/s4.2-skills-badges` |
| Milestone | M4 — Portfolio and progress |
| Depends on | M3 (merged) |
| Relevant decisions | [D-029](../../decisions/D-029-skill-levels-and-badges.md), [D-028](../../decisions/D-028-evidence-uploads.md), [D-020](../../decisions/README.md) (tenancy) |
| Design screen | 3 — Home, "My four pillars" card (levels). Badges are drawn on screen 8; here they get a small "My badges" row on Home until S4.3 builds My projects. |
| New dependencies | none |

**User story:** As a parent, I look at the photo or voice note from a finished mission and confirm it, so my child's pillar levels grow from real work. As a child, I see my level in each pillar and the badges I've earned.

## Acceptance criteria
- **Parent, "Check work" page** (`/parent/check-work`, link in the parent nav with a count like Approvals): lists finished missions (done, with evidence) not yet confirmed, for all the family's children, newest first. Each shows child name + avatar, project title, mission title, pillar tag, its photos (thumbnails, tap to open) and voice notes (audio player), and the reflection text. One button **Confirm**. Empty state: "Nothing to check right now."
- Confirm is idempotent (double tap = one row). Only missions that are finished, of this family, with Ready evidence can be confirmed (else 404 / 409 `mission_not_finished`). Show missions **cannot** be confirmed for a level (they are not listed; API 409 `not_a_pillar_mission`).
- **Levels** per pillar from confirmed missions (D-029): 0–1 Spark, 2–4 Practise, 5–9 Strong, 10+ Expert. A child with nothing confirmed shows Spark in all four.
- **Badges** (derived on read, D-029), each an `IBadgeRule`:
  - `first-mission` "First mission" — first mission finished (any pillar). Earned at that mission's CompletedAt.
  - `quest-stamp` "Quest stamp" — one per finished project: every mission done and each has Ready evidence (so all four pillars + Show). Earned at the assignment's CompletedAt. Shows the project title.
  - `pillar-practise-<pillar>` e.g. "Creator: Practise", one per pillar reaching Practise. Earned at the ConfirmedAt of the confirmation that crossed the threshold.
  Names are plain, child copy, final wording in the frontend/backend titles.
- **Child Home**: "My four pillars" card under the current project (screen 3: pillar name + level, pillar colours, level text not colour-only) and a "My badges" row (badge name, small pillar-coloured mark, newest first; empty: "Finish a mission to get your first badge."). Shows also when there is no current project.
- Parent can see each child's levels + badges too: on the existing "My children" list, a compact line per child, or on Check work — choose the simpler one and explain.
- Children never see another child's progress; parents only their family's (tenancy filter + explicit ChildId checks; cross-family 404).

## Backend part
- **Missions** (owner of mission progress) exposes a new small read-only public interface, e.g. `IMissionHistory`: for a child (or a family's children): finished missions `{ assignmentId, questId, missionKey, pillar, missionTitle, questTitle, completedAt }` and finished assignments `{ assignmentId, questTitle, completedAt }`. Pillar/title come via the existing `IQuestMissions` (Quests module) — do not read Quests tables from Missions. Keep it efficient: one query for progress rows, one batched call per distinct Quest (no N+1 per mission).
- **Portfolio** owns:
  - `portfolio.MissionConfirmations`: Id, FamilyId (ITenantOwned), ChildId, AssignmentId, MissionKey (text), Pillar (stored at confirm time, text/enum), ConfirmedAt, ConfirmedByUserId. Unique (AssignmentId, MissionKey). One migration.
  - `SkillLevels` (thresholds in one static place) + `PillarLevel` enum Spark/Practise/Strong/Expert.
  - `IBadgeRule` with one class per rule, all registered in DI; a `BadgeSnapshot` record (finished missions, finished assignments, evidence-ready mission keys, confirmations) built once per request and passed to every rule (rules are pure → unit-testable without a DB).
  - `ProgressService`: build snapshot → levels + badges.
- **Endpoints:**
  - Child policy: `GET /me/progress` → `{ pillars: [{ pillar, level, confirmedCount, nextLevelAt | null }], badges: [{ key, title, pillar | null, questTitle | null, earnedAt }] }` (pillars always all four, fixed order Create, Discover, Engineer, Build).
  - Adult policy: `GET /parent/check-work` → items `{ childId, childName, avatar, assignmentId, missionKey, questTitle, missionTitle, pillar, completedAt, reflection | null, evidence: [{ evidenceId, kind, contentType, url (read SAS, 5 min) }] }` (cap e.g. 50, newest first); `POST /parent/check-work/confirm` `{ assignmentId, missionKey }` → 204 | 404 | 409 codes above; `GET /parent/children/{childId}/progress` → same shape as `/me/progress`. Waiting count for the nav: include in an existing nav call or a `GET /parent/check-work/count` — choose and explain.
  - Reuse `IEvidenceStorage` read SAS (5 min) for parent views; parents may read evidence of their own family only. Never log SAS URLs.
- Endpoint names above are a suggestion; follow existing route conventions (`/approvals`, `/assignments/...`) and explain any change.

## Frontend part
- Regenerate the client. `features/portfolio/` gets `progress` (levels/badges components) and `check-work` (parent list) — or a new `features/progress` folder if cleaner; mirror the backend module.
- Child Home: `PillarLevels` card (screen 3 style: four rows, pillar colour dot/tag, level word) + `BadgeRow`. Server-fetched like `getCurrentAssignment` (Home must not break if this fails: hide the card).
- Parent: `/parent/check-work` page with nav link + count; Confirm via TanStack mutation, item leaves the list on success; loading/empty/error states; 44 px targets; images with alt text "Photo of <mission title>"; audio with controls.
- Tokens only, child copy on child screens, plain adult copy on parent screens.

## Tests
- Unit: level thresholds (0,1,2,4,5,9,10); each badge rule (none / earned / earned time / quest stamp needs evidence on every mission incl. Show / Show missions don't count toward levels).
- Integration (Postgres + Azurite): confirm happy path → level moves; idempotent confirm; confirm unfinished → 409; Show mission → 409; other family → 404; child cannot call parent endpoints (and parent cannot call `/me/progress` as child); check-work lists only unconfirmed finished missions with working read URLs; `/me/progress` returns all four pillars with Spark when empty; badges after finishing a whole Quest (stamp).
- Vitest: level/badge view helpers, nav count formatting if any.
- e2e: child finishes a mission → parent signs in → Check work shows it → Confirm → it leaves the list; child Home shows "My four pillars" and the "First mission" badge. Keep all existing specs green.

## Out of scope
My projects page and PDF (S4.3), parent ratings (S4.4), "new badge!" celebration / seen-state, un-confirming or rejecting work, judged badges (First Profit, Fair Tester), per-skill-tag levels, notifications.
