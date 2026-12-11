# Brief — S2.2 Child reviews the Quest and sends it to a parent

| | |
| --- | --- |
| Branch | `feature/s2.2-review-quest` (from `feature/s2.1-request-quest`; rebase on `develop` once PR #23 merges) |
| Milestone | M2 — Generate and approve Quests |
| Depends on | S2.1 |
| Relevant decisions | [D-017](../../decisions/D-017-shared-result-shape.md), [D-022](../../decisions/D-022-field-error-codes.md), [D-023](../../decisions/D-023-quest-storage.md), [D-024](../../decisions/D-024-ai-cost-limits.md) |
| Design screen | 5 — Your project idea (`docs/design/screens/05-project-idea.html`); the language toggle is out of scope (English only) |

**User story:** As a child, when my project is ready I can read it, ask for a new idea if I don't like it, and send it to my parent, so that a grown-up can say yes.

## Acceptance criteria
- When a request becomes Ready, the child goes straight to **Your project idea** for that Quest (`/projects/{questId}`).
- The page shows (screen 5): "Your project idea · <interests>", title, driving question, every mission in order with its pillar tag (Create/Discover/Engineer/Build colours; the final Show mission tagged "Show"), "You'll need" (materials in one plain line + estimated cost in rand), "Adult helps with" (adult steps and safety notes), and "Time" (sessions × minutes).
- **Give me a new idea:** starts a new request with the same inputs (interests, noticed text, sessions, minutes). It counts toward the daily limit and the monthly cap (D-024), shown kindly as in S2.1. The old Quest becomes `Replaced`; the child lands on the "Making your project…" page for the new request, then on the new Quest.
- **Send to my parent:** moves the Quest from `Draft` to `AwaitingApproval`. The page then says it was sent and the two buttons are gone. Sending twice, or sending/regenerating a Quest that isn't `Draft`, is refused (409 with `code`).
- A child sees only their own Quests: another child's (same or other family) Quest id → 404. Adults can't use these child endpoints (Child policy; the parent view is S2.3).
- Every Quest shown passed validation and safety review: the page only shows `StoredQuest` rows, which only the S2.1 pipeline writes; a test proves the stored content parses and validates.
- AI-generated text is rendered as text (never `dangerouslySetInnerHTML`).

## Backend part
- `QuestStatus` gains `Replaced` and `AwaitingApproval` (stored as strings; migration only if the column needs it).
- `GET /quests/{id}` (Child) → 200 `QuestView` (id, status, title, drivingQuestion, interests (display words of picked interests; `hasNoticedText` flag instead of echoing the free text is fine — choose and explain), sessions, minutesPerSession, missions[{key, order, pillar, title, minutes}], show {title}, materials summary (names) + estimatedTotalCostZar, adultSteps, safetyNotes) | 404. Read the stored JSON through the existing parser for its `SchemaVersion` (D-023). Mission steps/evidence prompts aren't needed on this screen (M3); leave them out unless trivial.
- `POST /quests/{id}/regenerate` (Child) → 202 `{ requestId }` | 404 | 409 `quest_not_draft` | 429 (same codes as S2.1). Reuse `QuestRequestService` so limits/validation are identical; mark the old Quest `Replaced` only after the new request is accepted (one transaction).
- `POST /quests/{id}/send` (Child) → 204 | 404 | 409 `quest_not_draft`. Status change is a conditional update (only from `Draft`).
- `GET /quest-requests/{id}` keeps working; Ready still returns `questId`.
- Thin endpoints, `Result` → ProblemDetails with `code`, Child policy, tenancy filter + child ownership.

## Frontend part
- Regenerate the client.
- Status page: on Ready, `router.replace` to `/projects/{questId}`.
- `/projects/[questId]` in the `(child-app)` group: screen 5 layout (main card + side panel that stacks on phones). Pillar tags use the pillar tokens with dark text; Show uses the accent/neutral style from the design.
- "Send to my parent" (primary) and "Give me a new idea" (secondary). After send: "Sent! Your parent will check it." For regenerate: go (replace) to `/projects/new/{requestId}`. Kind messages for 409/429. Disable buttons while pending.
- Loading / not-found / error states. Copy for 9–12. Tokens only, 44 px targets.
- Vitest for the view mapping (pillar → label/colour, cost/time text) and button state logic.
- Extend the e2e smoke flow: after "ready", it lands on the project page, sees the title and a mission per pillar, presses "Send to my parent" and sees the sent message (fake generator).

## Tests
- Integration: GET own Quest 200 with all fields; other child/other family 404; adult 401; stored content parses + validates; send Draft → AwaitingApproval, second send 409; regenerate → 202 + new request Queued with same inputs, old Quest Replaced, then new Quest Ready; regenerate when daily limit used up → 429 and old Quest stays Draft; regenerate non-Draft → 409.
- Unit: status transition rules.

## Out of scope
- The parent's approval page and "Waiting for you" list (S2.3). "My projects" list (screen 8, later). Mission steps / mission player (M3). Language toggle.
