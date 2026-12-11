# Brief — S2.4 Reuse approved Quests from the library

| | |
| --- | --- |
| Branch | `feature/s2.4-library-reuse` |
| Milestone | M2 — Generate and approve Quests |
| Depends on | S2.3 (merged) |
| Relevant decisions | [D-023](../../decisions/D-023-quest-storage.md), [D-024](../../decisions/D-024-ai-cost-limits.md), [D-025](../../decisions/D-025-quest-library-sharing.md), [D-026](../../decisions/D-026-library-age-band.md) |
| Plan entry | `docs/IMPLEMENTATION_PLAN.md` → S2.4 |

**User story:** As a child, when a project like the one I asked for already exists and a parent approved it, I can try it straight away or ask for a new one. That saves an AI call, so it is quicker and costs nothing.

## Acceptance criteria
- On **New project**, when the child asks **without** "something I noticed" text, the app first looks for a library match. If one exists it shows: "A project like this already exists. Try it or make a new one." with the library Quest's title, interests, sessions and minutes, and two buttons: **Try it** and **Make a new one**.
  - **Try it** gives the child their own copy as a **Draft** and opens `/projects/{newId}`. From there the S2.2 flow is unchanged (send to a parent, or "Give me a new idea", which runs a normal AI request with the same inputs). The child's own parent must still approve it (domain rule 4).
  - **Make a new one** runs today's request flow (AI generation).
  - No match, or noticed text entered → today's flow, with no offer shown.
- **A match** (all must hold):
  - The library Quest's status is `Approved` (later statuses such as "in progress" join in M3).
  - It is an **original**, not itself a library copy, so copies never multiply in the library.
  - Its source request had no free text (`UsedFreeText = false`, D-025).
  - Same `AgeBand` as the new request (always "9-12" today: one pool, D-026).
  - Same `Sessions` and `MinutesPerSession` as the child asked for.
  - Every interest of the library Quest is one the child picked (subset), so the child never gets a theme they did not ask for.
  - It is not one this child already has: not made for this child, and not already copied by this child.
  - It can come from any family. When several match, prefer the most interests in common, then the newest approval.
- **No AI call** happens for a match or a copy: no `AiCallLog` row, and the monthly cost cap does not block it.
  - A copy **does** count toward the child's 5 requests per day (D-024), so "5 new projects a day" stays one simple rule. Over the limit gives the same `daily_limit` error as today.
- Before saving, the copy is checked again with `QuestValidator` (deterministic and free) in case the rules changed since it was made. If the check fails, there is no copy, and the frontend falls back to "Make a new one".
- **Privacy:** the library offer and the copy expose only the Quest content (title, missions and so on) and its interests. They never expose the other family's ids, child, or request. Quest content made without free text holds no family data, because the pipeline input is interests, sessions, minutes and age band only.
- Child policy only; adults and nobody signed in are refused, as for the other child Quest endpoints.

## Backend part
- **Library lookup:** a cross-family read that must bypass the tenant filter on purpose. Keep it in one small, clearly named service (for example `Modules/Quests/Library/QuestLibrary.cs`) with `IgnoreQueryFilters()` and explicit predicates. Select only what the offer needs and never return FamilyId or ChildId. Comment why it is safe (D-025).
- **Tracking copies:** add `StoredQuest.LibrarySourceQuestId` (nullable; null = original). A copy creates:
  - a `QuestRequestRecord` for the child (picked interests, sessions, minutes, `UsedFreeText = false`, status Done, `QuestId` set), so "Give me a new idea" and the daily count work unchanged;
  - a `StoredQuest` (Draft, this family and child, copied `Content`, `SchemaVersion`, `AgeBand` and `Interests`, `LibrarySourceQuestId` set).
  - Both in one SaveChanges. Use one migration.
- **Endpoints** (Child policy; names may change if the backend explains why):
  - `POST /quest-library/match` with the same body as `POST /quest-requests` (interests, noticed, sessions, minutesPerSession) → 200 `{ libraryQuestId, title, interests, sessions, minutesPerSession, missionCount }` or 204 when there is no match. Validate the body like a request. Noticed text present → 204.
  - `POST /quest-library/{libraryQuestId}/use` with body `{ interests, sessions, minutesPerSession }` (the child's picks, stored on the request) → 201 `{ questId }`. Re-check the match rules on the server (never trust the id alone) → 404 `library_quest_not_found` when it no longer matches. Daily limit → the existing `daily_limit` code. Validator failure → 409 `library_quest_invalid`.
- Logging: ids only.

## Frontend part
- Regenerate the client.
- `/projects/new`: on submit with no noticed text, call match first. Show the offer card (design style of screen 5's header plus the two buttons; no new design screen) with a pending state and errors.
  - **Try it** → use → `router.push('/projects/{questId}')`. On 404 or 409, quietly fall back to today's request flow.
  - **Make a new one** → today's flow.
- Child copy for a 9–12-year-old; 44 px targets; loading and error states.

## Tests
- **Integration:**
  - A match across families; no match when free text was used, the sessions or minutes differ, an interest is outside the child's picks, the Quest is not Approved, the Quest is a copy, or it is the child's own or already copied.
  - Ranking (most overlap, then newest).
  - A copy creates a Draft for the child with nothing of the other family. "Give me a new idea" on a copy queues an AI request.
  - A copy counts toward the daily limit; a copy works when the monthly cap is reached; no AiCallLog row.
  - Use on a no-longer-matching id → 404. Adult or nobody → 403/401.
- **Unit:** the match and ranking rules if they are pure.
- **e2e:** family A's child makes a project, and A's parent approves it. Family B's child picks the same interests and sees the offer, presses Try it, lands on the Draft page and sends it. B's parent sees it in Approvals.

## Out of scope
- Ratings in matching (M5).
- Band-specific pools (D-026).
- A browsable library page.
- Showing who made the original.
