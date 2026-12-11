# S2.3 — Parent approves or rejects

| | |
| --- | --- |
| Milestone | M2 — Generate and approve Quests |
| Branch / PR | `feature/s2.3-parent-approval` / #25 |
| User story | As a parent, I see the projects my children sent me, check what each needs and what I must help with, and approve it or ask for a new idea, so that no AI project reaches my child without my yes. |
| Relevant decisions | [D-017](../../decisions/D-017-shared-result-shape.md), [D-022](../../decisions/D-022-field-error-codes.md), [D-023](../../decisions/D-023-quest-storage.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S2.2 |

## What was built

- **User-visible:**
  - Parents get an **Approvals** page (`/parent/approvals`, design screen 6). Each card shows who sent the project, its title, sessions and minutes, "All four pillars, plus a Show", the materials cost, "Safety check passed", what the adult helps with, and safety notes. "View all N missions" opens the mission list inline.
  - **Approve** or **Ask for a new idea**. A status line confirms the answer, and the card leaves the list. "Nothing waiting." shows when the list is empty.
  - The parent nav has "Approvals" with a count badge, plus "My children" to get back to `/parent`. The parent home shows "N waiting — review" when N > 0.
  - The child's project page shows the outcome: "Your parent said yes! You can start soon." or "Your parent asked for a new idea." with a **New project** link.
- **Backend:**
  - New **Missions** module (`missions` schema) with the `QuestAssignments` table (Id, FamilyId, ChildId, QuestId unique, Status `Active`, CreatedAt) and the public interface `IQuestAssignments.CreateAsync`.
  - Families gets the public interface `IFamilyChildren.GetNamesAsync`, so Quests can show child names without reading Families' tables.
  - `QuestStatus` gains `Approved` and `Rejected`. `Quests.SentAt` records when the child sent it (used for newest-first order).
  - Migration `AddQuestAssignmentsAndSentAt`.
  - `Modules/Quests/Approval/`: `ApprovalService`, `ApprovalEndpoints`, `ApprovalMapper`, DTOs and error codes.
  - Endpoints (Adult policy): `GET /approvals`, `POST /approvals/{id}/approve`, `POST /approvals/{id}/reject`. These return 204, 404 `quest_not_found` or 409 `quest_not_awaiting_approval`.
- **Frontend:**
  - `features/approvals/`: `approvalView.ts` (pure text and outcome mapping), `api/approvalCalls.ts`, `api/getWaitingCount.ts` (server side), `hooks/useApprovals.ts`, and components `ApprovalsView`, `ApprovalCard`, `CardFacts`, `MissionDisclosure`, `ParentNavLinks`.
  - The route file `app/(parent)/parent/approvals/page.tsx`.
  - `questView.ts` gains `statusNote` and `showNewProjectLink` for the child's page.
- **Tests:**
  - 15 integration tests in `ApprovalEndpointTests`: list contents and order, approve, reject, double approve, 4 concurrent approves (one assignment), approve vs reject, Draft refused, child session and kid mode 403, signed out 401, another family 404 with nothing changed and not listed. Plus one test that the child's `GET /quests/{id}` shows the outcome.
  - Vitest tests for `approvalView` and the new `questView` helpers.
  - Playwright: the smoke flow now goes through approval. The new `s2.3-parent-approval.spec.ts` covers two waiting projects (approve one, reject the other), the badge, status lines, the child's page for each, "already answered" from a second tab, the keyboard toggle, 44 px targets, the child-session gate and the signed-out redirect.
  - Final counts: 503 unit, 190 integration, 116 Vitest, 4 e2e specs.

## Why

Domain rule 4: no generated Quest reaches a child without schema validation, rule checks, safety review **and adult approval**. S2.1 and S2.2 built the first three steps and let the child send a Quest. This slice adds the adult's yes or no. It also creates the `QuestAssignment` that M3 (doing missions) will build on. So it comes right after S2.2 and before library reuse (S2.4), which only reuses approved Quests.

## How it works

### Data flow

```mermaid
sequenceDiagram
    participant P as Parent (browser)
    participant API as /approvals endpoints
    participant S as ApprovalService (Quests)
    participant F as IFamilyChildren (Families)
    participant M as IQuestAssignments (Missions)
    participant DB as PostgreSQL
    P->>API: GET /approvals
    API->>S: ListAsync
    S->>DB: Quests WHERE Status = AwaitingApproval (tenant filter)
    S->>F: GetNamesAsync(childIds)
    S-->>P: PendingApproval[] (newest SentAt first)
    P->>API: POST /approvals/{id}/approve
    API->>S: ApproveAsync
    S->>DB: BEGIN; UPDATE Quests SET Status=Approved WHERE Id=… AND Status=AwaitingApproval
    alt 1 row changed
        S->>M: CreateAsync(questId, childId)
        M->>DB: INSERT missions.QuestAssignments; COMMIT
        S-->>P: 204
    else 0 rows
        S->>DB: ROLLBACK
        S-->>P: 409 quest_not_awaiting_approval
    end
```

1. **List.** `ApprovalService` reads Quests that are waiting (the EF global query filter limits rows to the signed-in family). It asks Families for the child names and maps each stored Quest's JSON to a card DTO with `ApprovalMapper`.
2. **Approve.** First a read checks that the Quest exists (404 if not) and that the move is allowed (`QuestTransitions`). Then, in one transaction, a conditional `ExecuteUpdate` changes the status only if it is still `AwaitingApproval`. If it changed one row, Missions inserts the assignment on the same connection, and both commit together.
3. **Reject.** Same check and the same conditional update to `Rejected`. No assignment, so no transaction is needed.
4. **Frontend.** The page is a Server Component. The waiting count for the badge and home link is fetched on the server, once per request; if anything fails it counts as 0, so the badge can never break the parent area. The list and the answer buttons are a client component using TanStack Query; after an answer the list refetches and `router.refresh()` updates the badge. A 409 or 404 shows "This project was already answered." A 401 or kid-mode 403 refreshes the page so the layout shows sign-in or the "Grown-ups only" gate.

### Key files

| File | Role |
| --- | --- |
| `backend/src/NextGenMinds.Api/Modules/Quests/Approval/ApprovalService.cs` | List, approve (transaction + conditional update), reject |
| `backend/src/NextGenMinds.Api/Modules/Quests/Approval/ApprovalEndpoints.cs` | Thin endpoints, Adult policy, `Result` → ProblemDetails |
| `backend/src/NextGenMinds.Api/Modules/Missions/QuestAssignments.cs` | Missions' public write for assignments |
| `backend/src/NextGenMinds.Api/Modules/Families/` (`IFamilyChildren`) | Child names for other modules |
| `backend/tests/NextGenMinds.IntegrationTests/Quests/ApprovalEndpointTests.cs` | Approval behaviour, concurrency, access |
| `frontend/features/approvals/components/ApprovalsView.tsx` | List, answer flow, states |
| `frontend/features/approvals/api/getWaitingCount.ts` | Server-side count for nav badge and home |
| `frontend/e2e/s2.3-parent-approval.spec.ts` | Two-project flow, races, gate, a11y checks |

### Domain and safety rules enforced

- **Rule 4 (adult approval):** only Adult-policy endpoints can move a Quest out of `AwaitingApproval`, and `Approved`, `Rejected` and `Replaced` are final in `QuestTransitions`. Draft Quests cannot be approved (409, tested).
- **Rule 5 (children never act as adults):** child sessions and kid mode get 403 (integration tests), and the page shows the "Grown-ups only" gate (e2e).
- **Tenancy:** the global query filter covers both reads and `ExecuteUpdate`; another family's Quest id gives 404 and changes nothing (tested). The assignment's FamilyId comes from the current user, and ChildId from the tenant-filtered Quest row.
- **Module rules:** Quests never touches `missions.*` or `families.*` tables; it calls `IQuestAssignments` and `IFamilyChildren`. No cross-schema foreign key.
- **Honest card:** every check line ("All four pillars", "Safety check passed", materials cost) is something the stored Quest is guaranteed to have passed.
- **Logging:** ids only, never child names.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Conditional `UPDATE … WHERE Status = AwaitingApproval` as the guard, plus a unique index on `QuestId` | Optimistic concurrency token, or a row lock with `SELECT … FOR UPDATE` | One round trip, no extra column. Under READ COMMITTED the second writer re-checks the condition after the lock wait, so exactly one answer wins (tested with 4 parallel approves). | If a retrying execution strategy (`EnableRetryOnFailure`) is added, wrap the transaction in `CreateExecutionStrategy().ExecuteAsync` (comment in code). |
| Missions writes on the shared DbContext inside the caller's transaction | Outbox or domain event from Quests to Missions | Simple and atomic in a modular monolith with one database. | Revisit if Missions ever becomes a separate service. `CreateAsync` saves all tracked changes in the shared context (documented on the interface). |
| Badge count = length of the `/approvals` list | A separate count endpoint | One endpoint, and a family has few waiting projects. | Add a count endpoint if the list gets large or slow. |
| Card avatar = child's initial on the Create colour | Add the avatar to the payload | The payload stayed minimal; the initial is clear enough. | Add the avatar if parents with several children find it hard to tell cards apart. |
| "Ask for a new idea" only rejects | Reject and auto-generate a new Quest | Keeps the child in control of their interests and avoids paid AI calls the child didn't ask for. | Revisit with parent feedback. |
| "My children" nav link added | No link back | The new nav needed a way back to `/parent`. | Small addition beyond the screen; easy to remove. |

## Known limitations and follow-ups

- Out of scope on screen 6: **Edit**, **In progress**, **Rate**, **Portfolios** (later milestones).
- No "My projects" list for the child yet (design screen 8, M3).
- An approved Quest shows "You can start soon." until the mission player exists (M3).
- The rejected Quest doesn't carry the parent's reason; a short optional note could be a later addition.
- The status line shows only the latest answer when several are made quickly.

## How to try it

1. `docker compose up -d`, then run the API (`dotnet run --project backend/src/NextGenMinds.Api`, uses the Fake generator) and the web (`cd frontend && npm run dev`).
2. Sign up as a parent, add a child, unlock the child login, log in as the child and make a project. Send it.
3. Log out of the child and sign in with the parent password. The parent home shows "1 waiting — review". Open **Approvals**, view the missions, and approve or ask for a new idea.
4. Log the child in again and open the project: it shows the answer.
