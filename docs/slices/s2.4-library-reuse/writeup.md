# S2.4 — Reuse approved Quests from the library

| | |
| --- | --- |
| Milestone | M2 — Generate and approve Quests |
| Branch / PR | `feature/s2.4-library-reuse` / #26 |
| User story | As a child, when a project like the one I asked for already exists and a parent approved it, I can try it straight away or ask for a new one, which saves an AI call. |
| Relevant decisions | [D-023](../../decisions/D-023-quest-storage.md), [D-024](../../decisions/D-024-ai-cost-limits.md), [D-025](../../decisions/D-025-quest-library-sharing.md), [D-026](../../decisions/D-026-library-age-band.md) (new) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S2.3 |

## What was built

- **User-visible:**
  - On **New project**, when the child asks without "something I noticed", the app first looks in the library.
  - If an approved project fits, it shows "A project like this already exists. Try it or make a new one." with the title, interests, missions, sessions and minutes.
  - **Try it** gives the child their own Draft copy at once (no waiting for the AI). They send it to their parent as usual.
  - **Make a new one** runs the normal AI request.
  - No match, or noticed text, means no offer.
- **Backend:**
  - `Modules/Quests/Library/`:
    - `QuestLibrary`: the only cross-family read.
    - `QuestLibraryService`: match, then use.
    - `QuestLibraryEndpoints`, plus DTOs and a mapper.
  - Endpoints (Child policy):
    - `POST /quest-library/match` returns 200 with an offer, or 204.
    - `POST /quest-library/{id}/use` returns 201 `{questId}`, 404 `library_quest_not_found`, 409 `library_quest_invalid`, or 429 `daily_limit_reached`.
  - New `StoredQuest` columns:
    - `LibrarySourceQuestId`: null on an original.
    - `ApprovedAt`: stamped by `ApprovalService`. Older approved rows are backfilled from `SentAt` or `CreatedAt`.
  - Indexes: a unique filtered index on (ChildId, LibrarySourceQuestId) and one on Status. Migration `AddQuestLibraryCopies`.
  - `DailyRequestLimit`: one shared "5 a day" check, used by new requests and library copies.
  - New decision D-026: one library pool for ages 9–12 (Ntsika's choice).
- **Frontend:**
  - The `useNewProjectFlow` hook (TanStack mutations: match, use, request). The offer is read from the match mutation's data, never copied into state.
  - `NewProjectOffer` and `LibraryOfferCard` components, `libraryCalls.ts`, `useLibraryQuest.ts`, and `libraryOffer.ts` with tests.
- **Tests:**
  - 39 library integration tests covering:
    - every match and no-match rule, and the ranking;
    - privacy (the offer has exactly six fields; the copy carries nothing of the other family);
    - no AI call and no AiCallLog row;
    - the daily limit counts copies, and the monthly cap doesn't block them;
    - the validator re-check;
    - double taps, and 404 when a match stops holding;
    - the copy still needs this family's parent, and the original family can't approve it;
    - an approved copy is never offered again.
  - `TenantFilterBypassTests`: fails the build if `IgnoreQueryFilters` appears outside `QuestLibrary` and the two background-job files.
  - Unit tests for the offer mapper. Vitest for the offer helpers.
  - Playwright: new `s2.4-library-reuse.spec.ts` (family A makes a project and it is approved; family B tries it, sends it, and B's parent sees it; family C chooses "Make a new one").
  - Shared `e2e/helpers.ts`, with `generateNewProject` pressing "Make a new one" when an offer appears, so the older specs are not affected by the library.
  - Final counts: 507 unit, 229 integration, 119 Vitest, 5 e2e specs.

## Why

Every new Quest costs an AI call (D-024), and a child waits for it. Once parents start approving Quests, many requests will look alike: the same interests, sessions and minutes. Reusing an approved one is instant and free. It is also a little safer, because that Quest has already been through the full pipeline and one adult's review. D-025 sets the privacy line: only Quests made from picked interests, never from free text, can be shared. This slice comes last in M2 because it needs approved Quests (S2.3) to exist.

## How it works

### Data flow

```mermaid
sequenceDiagram
    participant C as Child (browser)
    participant API as /quest-library endpoints
    participant S as QuestLibraryService
    participant L as QuestLibrary (cross-family read)
    participant DB as PostgreSQL
    C->>API: POST /quest-library/match {interests, sessions, minutes}
    API->>S: MatchAsync
    S->>L: FindBestAsync(criteria)
    L->>DB: Approved originals, no free text, 9-12, same sessions+minutes, interests ⊆ picks, not this child's (IgnoreQueryFilters)
    L-->>S: LibraryCandidate (no family/child/request ids)
    S-->>C: 200 offer | 204
    C->>API: POST /quest-library/{id}/use {interests, sessions, minutes}
    API->>S: UseAsync
    S->>L: re-check the same rules by id
    S->>S: DailyRequestLimit, QuestValidator
    S->>DB: INSERT Ready QuestRequestRecord + Draft StoredQuest (LibrarySourceQuestId) in one SaveChanges
    S-->>C: 201 {questId} → /projects/{questId}
```

1. **Match.** The frontend sends the same body it would send to `/quest-requests`. If there is noticed text, the service returns 204 straight away. Otherwise `QuestLibrary` runs one query across all families:
   - Approved originals.
   - The source request had no free text.
   - Same age band ("9-12") and same sessions and minutes.
   - Every interest of the source request is one the child picked.
   - Not made for, and not already copied by, this child.
   - Ranked by the most interests in common, then the newest `ApprovedAt`.
   
   It projects only what the offer needs.
2. **Use.** The id from the browser is not trusted: the same rules are checked again for that id. Then the daily limit is checked and `QuestValidator` re-runs on the stored content (free, deterministic). Finally a `QuestRequestRecord` (status Ready, the child's picks) and a Draft `StoredQuest` are saved together. The request record means "Give me a new idea" and the daily count work on a copy exactly as on any Quest.
3. **After that** the copy is an ordinary Draft in the child's family: S2.2 send, then S2.3 approval by this family's parent.
4. **Frontend.** `useNewProjectFlow` runs match first. A 200 shows the offer, read from the mutation's data. **Try it** calls use and routes to the project. A 404 or 409 falls back quietly to the normal request, and a 429 shows the daily-limit message.

### Key files

| File | Role |
| --- | --- |
| `backend/src/NextGenMinds.Api/Modules/Quests/Library/QuestLibrary.cs` | The only tenant-filter bypass: match rules and projection |
| `backend/src/NextGenMinds.Api/Modules/Quests/Library/QuestLibraryService.cs` | Match, use (re-check, limit, validator, copy) |
| `backend/src/NextGenMinds.Api/Modules/Quests/Requests/DailyRequestLimit.cs` | One "5 a day" check for requests and copies |
| `backend/src/NextGenMinds.Api/Shared/Persistence/Migrations/20261211124549_AddQuestLibraryCopies.cs` | New columns, indexes, ApprovedAt backfill |
| `backend/tests/NextGenMinds.IntegrationTests/Quests/QuestLibraryEndpointTests.cs` | Library behaviour, privacy, limits, races |
| `backend/tests/NextGenMinds.UnitTests/Quests/Library/TenantFilterBypassTests.cs` | Guards where the tenant filter may be bypassed |
| `frontend/features/quests/hooks/useNewProjectFlow.ts` | Match → offer → use or new request |
| `frontend/features/quests/components/NewProjectOffer.tsx` | Offer card and its messages |
| `frontend/e2e/s2.4-library-reuse.spec.ts` | Three-family flow |

### Domain and safety rules enforced

- **Privacy and tenancy:**
  - The bypass lives in one class, has explicit predicates, and is guarded by a unit test.
  - The offer and the copy carry no other family's ids, child or request text. Free-text Quests are never offered (D-025).
  - A copy belongs to the taker's family and child.
- **Rule 4 (adult approval):** a copy starts as a Draft and needs this family's parent. The original family's parent cannot see or approve it (tested).
- **Rule 4 (validation):** `QuestValidator` re-runs before a copy is saved.
- **Rule 8 and D-024 (cost):** a copy makes no AI call, so there is no AiCallLog row. It counts toward the 5-a-day limit but not the monthly cap.
- **Rule 5:** Child policy only.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| One 9–12 pool (D-026) | Separate 9-10 / 11-12 pools | All Quests are written for 9-12 today; simplest, fills fastest | Revisit if younger children find shared Quests too hard |
| The library Quest's interests must all be in the child's picks | Any overlap | The child never gets a theme they didn't ask for | Fewer matches; loosen if the library stays empty |
| Exact sessions and minutes | Nearest fit | A Quest is built for its session plan | Fewer matches |
| Copy the content into a new row | Point to the original | The copy has its own status, family and approval; the original stays untouched | Duplicate JSON per copy (small) |
| A copy counts toward 5 a day | Free copies | One simple rule for children and parents; stops farming | A child at the limit can't take a free copy |
| Separate match call before the request | Fold the offer into `POST /quest-requests` | Keeps the request endpoint unchanged and the offer explicit | One extra round trip per submit |
| Unique filtered index against double taps | Lock or transaction | The database guarantees one copy per child per source | The losing tap gets 404, and the frontend then falls back to a normal request |
| Only originals are offered | Offer approved copies too | No duplicates in the library | — |

## Known limitations and follow-ups

- Ratings don't affect matching yet (M5).
- The copied Draft shows the child's own picks as its interests, not the original's narrower set, because the page reads the request. Check with children in M3.
- The daily-limit count runs outside a transaction, so two requests at once can go one over the limit (known since S2.1).
- The Status index is weak on its own. A partial index on approved originals would fit the library query better once volumes grow.
- There is no browsable library page, and the original's maker is never shown (by design).
- One e2e run and one integration run failed once each and then passed on every re-run. CI is the next check.

## How to try it

1. Run `docker compose up -d`, the API, and the web app (Fake generator).
2. **Family A:** the child picks interests and makes a project with the default sessions and minutes, then sends it. The parent approves it in **Approvals**.
3. **Family B** (sign up in another browser or after signing out): the child picks the same interests (or more) with the same sessions and minutes and presses **Generate my project**. The offer appears. Press **Try it**.
4. The Draft opens at once. Send it, and B's parent sees it in **Approvals**.
