# S2.2 — Child reviews the Quest and sends it to a parent

| | |
| --- | --- |
| Milestone | M2 — Generate and approve Quests |
| Branch / PR | `feature/s2.2-review-quest` / [#24](https://github.com/Silva3012/nextgen-minds/pull/24) |
| User story | As a child, when my project is ready I can read it, ask for a new idea if I don't like it, and send it to my parent, so that a grown-up can say yes. |
| Relevant decisions | [D-017](../../decisions/D-017-shared-result-shape.md), [D-022](../../decisions/D-022-field-error-codes.md), [D-023](../../decisions/D-023-quest-storage.md), [D-024](../../decisions/D-024-ai-cost-limits.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S2.1 |

## What was built

- **User-visible:**
  - When a project is ready, the child lands on **Your project idea** at `/projects/{questId}` (design screen 5). It shows:
    - "Your project idea · Music + Food", then the title and the driving question;
    - every mission in order, with its pillar tag and the Show mission last;
    - a side panel with "You'll need" (materials and about how many rand), "Adult helps with" and "Time".
  - **Send to my parent** marks the project as waiting for a parent and shows "Sent! Your parent will check it."
  - **Give me a new idea** makes a fresh project from the same choices. The old one is marked replaced.
- **Backend** (`Modules/Quests/Review/`):
  - `GET /quests/{id}` returns a `QuestView`.
  - `POST /quests/{id}/send` and `POST /quests/{id}/regenerate`.
  - All three require a child session.
  - `QuestStatus` gains `AwaitingApproval` and `Replaced`. The column is a string, so there is no migration.
- **Frontend:**
  - `/projects/[questId]` with `QuestReview`, `MissionList`, `QuestSidePanel` and `QuestActions`.
  - Hooks: `useQuest` and `useReviewQuest`.
  - Pure mapping: `questView.ts` and `reviewProblems.ts`.
  - The "Making your project…" page now goes straight to the project when it is ready.
- **Tests:**
  - 7 new unit tests: allowed status moves, and the view mapper (display words only, order, Show last).
  - 13 new integration tests:
    - every field;
    - the stored content validates;
    - other child or other family gives 404;
    - an adult gets 401;
    - send, then 409;
    - 4 taps at once give one success;
    - regenerate keeps the same inputs;
    - 3 regenerates at once give one success;
    - a 429 keeps the Quest as Draft;
    - non-Draft gives 409.
  - Vitest: 93 in total.
  - Playwright: the smoke flow now opens the project and sends it, and a new spec covers a new idea, the replaced page and a send from a second tab.
  - Totals: 472 unit, 173 integration, 93 Vitest, 3 e2e.

## Why

S2.1 stopped at "Your project is ready!". A child has to see the plan before anyone approves it. Rule 4 puts an adult between the AI and the child's work, and S2.3 builds that approval, so this slice gives it something to approve. The child also gets one simple way out of an idea they don't like, inside the same cost limits (D-024).

## How it works

### Data flow

1. `GET /quest-requests/{id}` reports `Ready` with a `questId`. The status page replaces itself with `/projects/{questId}`.
2. `GET /quests/{id}` goes through `QuestReviewService`:
   - It finds the `StoredQuest` under the family filter **and** `ChildId == current child`.
   - It parses the stored JSON with the existing `QuestParser`.
   - `QuestViewMapper` builds the view.
   - The interests come from the request's picked keys (display words) plus a `hasNoticedText` flag. The child's typed words are never sent back.
3. **Send:** one conditional `ExecuteUpdate` moves `Draft` to `AwaitingApproval`. If no row changed, the answer is 409 `quest_not_draft`, so a double tap can't send twice.
4. **Regenerate:**
   - `QuestRequestService.RegenerateAsync` reads the old Quest and its request.
   - It runs the same validation, daily limit and monthly cap as a new request (shared `EnqueueAsync`).
   - Then, in one transaction, it inserts the new request and moves the old Quest from `Draft` to `Replaced`, with the `Draft` predicate. If no Draft row matched, because another tap won, it rolls back and answers 409.
   - The new id is queued for the S2.1 worker.
5. The page shows buttons only for `Draft`.
   - A 409 or 404 makes it reload the Quest and show the real state: sent, replaced or not found.
   - A 429 shows the server's kind sentence.
   - A 401 sends the child to `/login/child`.

### Key files

| File | Role |
| --- | --- |
| `backend/.../Quests/Review/QuestReviewService.cs` | Read a Quest; send to parent |
| `backend/.../Quests/Requests/QuestRequestService.cs` | Create and regenerate share one validated, limited path |
| `backend/.../Quests/Requests/QuestTransitions.cs` | The allowed status moves |
| `backend/.../Quests/Review/QuestViewMapper.cs`, `QuestView.cs` | What the child's page receives |
| `backend/.../Quests/Review/QuestEndpoints.cs` | Thin endpoints, `Result` → ProblemDetails `code` |
| `frontend/features/quests/components/QuestReview.tsx` | Screen 5 layout |
| `frontend/features/quests/components/QuestActions.tsx` | Send / new idea, error handling |
| `frontend/features/quests/questView.ts` | Header, pillar tags, cost and time text, button state |

### Domain and safety rules enforced

- **Rule 1 (four pillars plus Show):** every mission is shown with its pillar, and the Show mission comes last. The validator guarantees coverage.
- **Rule 4 (no Quest reaches a child unchecked):** the page reads only `StoredQuest` rows, and only the S2.1 pipeline (validation, rules, safety review) writes them. A test re-validates the stored content. Sending moves it toward adult approval (S2.3).
- **Rule 5 (child sessions):** child policy, plus checks of the child's own id and the family filter on every endpoint.
- **Rule 6 (minimal child data):** the child's typed text stays on the server; the page gets a flag. Logs carry ids only.
- **Security:** AI text is rendered as plain text. QA saved an HTML title through the database, and it showed as text.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| `hasNoticedText` flag | Echo the child's typed words | Keeps child-typed text out of responses and screens | The header says "something you noticed" instead of the words |
| A new idea counts toward the daily limit | Free retries | Each new idea is a paid AI run (D-024) | A child who dislikes 5 ideas waits until tomorrow |
| Old Quest kept as `Replaced` | Delete it | Keeps history and makes concurrent taps safe | Rows accumulate; cleanup can come later |
| Unreadable stored Quest → 404 (logged by id) | 500 | The child can't fix it; the log tells us | Corrupt data looks like "not found" to the child |
| Parser picks the version from the JSON's `schemaVersion` | Pick by the `SchemaVersion` column | Only v1 exists | Choose the reader by the column when a v2 shape lands (D-023) |
| Daily count outside the transaction | Lock per child | Simple, one instance (D-019) | Taps at the same instant can go one over the limit (same as S2.1) |
| `show` has `audience` and `format` too | Title only | Kept on purpose for the parent's view in S2.3 | Unused on the child's page |

## Known limitations and follow-ups

- The parent can't see or approve sent projects yet. That is S2.3.
- There is no "My projects" list yet (screen 8). A child reaches a project through the request flow.
- Mission steps and evidence prompts aren't shown. That is M3, the mission player.
- Integration-test helpers build SQL with interpolated GUIDs (tests only). Parameterise them later.

## How to try it

1. `docker compose up -d`, `dotnet run --project backend/src/NextGenMinds.Api`, `cd frontend && npm run dev`.
2. Sign up, add a child, let the child log in, open **New project**, pick an interest and press **Generate my project**.
3. You land on the project page. Try **Give me a new idea**, then **Send to my parent**.
