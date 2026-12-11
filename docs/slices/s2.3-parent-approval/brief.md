# Brief — S2.3 Parent approves or rejects

| | |
| --- | --- |
| Branch | `feature/s2.3-parent-approval` |
| Milestone | M2 — Generate and approve Quests |
| Depends on | S2.2 (merged) |
| Relevant decisions | [D-017](../../decisions/D-017-shared-result-shape.md), [D-022](../../decisions/D-022-field-error-codes.md), [D-023](../../decisions/D-023-quest-storage.md) |
| Design screen | 6 — Parent approval (`docs/design/screens/06-parent-approval.html`). Out of scope on that screen: **Edit**, **In progress**, **Rate**, **Portfolios** (later milestones). |

**User story:** As a parent, I see the projects my children sent me, check what each needs and what I must help with, and approve it or ask for a new idea, so that no AI project reaches my child without my yes (domain rule 4).

## Acceptance criteria
- The parent area gets **Approvals** (nav item and a short "N waiting" note on the parent home). `/parent/approvals` lists every Quest in the family with status `AwaitingApproval`, newest first, one card each (screen 6):
  - "<child name> wants to start", title, "6 sessions · about 45 minutes each", "All four pillars, plus a Show", "Materials about R45", "Safety check passed", "You help with: <adult steps>", and safety notes.
  - **View all N missions** expands the mission list (pillar tag + title + minutes) inline.
  - **Approve** and **Ask for a new idea** buttons.
  - Empty state: "Nothing waiting. When your child sends a project, it shows up here."
- **Approve:** `AwaitingApproval → Approved`, and a `QuestAssignment` is created for that child and Quest (Missions module, `missions` schema). Both in one transaction. Approving twice, or approving a Quest that isn't `AwaitingApproval`, → 409 `quest_not_awaiting_approval`; still exactly one assignment.
- **Ask for a new idea:** `AwaitingApproval → Rejected`. No assignment.
- The child's project page (`/projects/{id}`) shows the outcome: Approved → "Your parent said yes! You can start soon." (the mission player is M3). Rejected → "Your parent asked for a new idea." with a link to **New project**.
- Adult policy only (kid mode and child sessions are refused, as for every adult endpoint): a child can never approve. Another family's Quest id → 404.
- Every "check" line on the card is a fact the system guarantees (stored Quests passed schema, rules incl. pillar coverage and safety review); don't invent extra checks.

## Backend part
- `QuestStatus` gains `Approved` and `Rejected` (string column; no migration for it).
- **Missions module** (new, `Modules/Missions/`, `missions` schema): `QuestAssignment` (Id, FamilyId (ITenantOwned), ChildId, QuestId (unique), Status `Active`, CreatedAt), one migration, and a small public interface (e.g. `IQuestAssignments.CreateAsync(...)`) that Quests calls. Quests must not touch Missions' table directly. Use one DbContext transaction for status change + assignment.
- Child names for the cards: Quests doesn't query Families tables; use or add a small Families public interface (e.g. names of a family's children by id).
- Endpoints (Adult policy, under e.g. `/approvals` or `/parent/quests` — choose and explain):
  - `GET` list → `[{ questId, childId, childName, title, sessions, minutesPerSession, missionCount, estimatedTotalCostZar, adultSteps, safetyNotes, missions[{order, pillar, title, minutes}], sentAt }]`
  - `POST …/{id}/approve` → 204 | 404 | 409
  - `POST …/{id}/reject` → 204 | 404 | 409
  - A count for the parent home can be the list length (no separate endpoint needed unless simpler).
- Record when the Quest was sent (`SentAt`) if not already stored, for ordering (migration if needed).
- Child's `GET /quests/{id}` already returns status; make sure `Approved`/`Rejected` serialise.

## Frontend part
- Regenerate the client.
- Parent nav: "Approvals" (with count badge if cheap). Parent home: "N waiting" link when N > 0.
- `/parent/approvals`: screen 6 cards, expandable missions, Approve (primary) / Ask for a new idea (secondary), pending states, kind 409 handling (refetch). After approve: card leaves the list with a short confirmation ("Approved. Lwazi can start soon.").
- Child project page: Approved / Rejected states as above.
- Tokens only, 44 px, server components by default, TanStack Query, adult copy is plain and friendly (parents), child copy for 9–12.
- Vitest for card mapping and state logic. Extend the e2e smoke flow: after the child sends the project and logs out, the parent signs in at the gate, opens Approvals, sees the card, approves it; then (optional) the child sees "Your parent said yes!".

## Tests
- Integration: list shows only own family's AwaitingApproval Quests with child names; approve → Approved + one assignment (same family/child); double approve 409 with one assignment; concurrent approves → one success; reject → Rejected, no assignment; approve after reject 409; another family 404; child session / kid mode → 403; no adult 401; the child's GET shows Approved/Rejected.
- Unit: transitions.

## Out of scope
- Editing a Quest, ratings, "In progress", portfolios, notifications by email, the mission player (M3).
