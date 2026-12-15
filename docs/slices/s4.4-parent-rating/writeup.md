# S4.4 — Parent rates a Quest

| | |
| --- | --- |
| Milestone | M4 — Portfolio and progress |
| Branch / PR | `feature/s4.4-parent-rating` / see PR |
| User story | As a parent, after my child finishes a project I give it 1–5 stars and an optional comment, so good Quests are offered more often from the library and poor ones stop being offered. |
| Relevant decisions | [D-025](../../decisions/D-025-quest-library-sharing.md), [D-026](../../decisions/D-026-library-age-band.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S4.3 |

## What was built

- **User-visible:** on **My children** (`/parent`), a "How did these projects go?" section lists the family's finished projects.
  - Each project shows the child's name, the finished date, a 1–5 star choice, an optional comment (up to 280 characters) and **Save**.
  - A rated project collapses to "You gave <title> 4 stars" with **Change**, which reopens the form with the old values.
  - The section is hidden when nothing is finished. If the list fails to load, it shows an error with **Try again**.
- **Library:** projects are still offered by interest match first. Among equal matches, higher-rated Quests now come first, and a Quest whose average is 2 stars or less is no longer offered at all.
- **Backend:**
  - Table `quests.QuestRatings`: unique (FamilyId, QuestId), a check that stars are 1–5, and an index on RatedQuestId. Migration `AddQuestRatings`.
  - `QuestRatingService`, `RatingValidator` and the endpoints `GET /parent/ratings` and `PUT /quests/{questId}/rating`.
  - `IFinishedProjects`, owned by Quests and implemented in Missions.
  - `QuestLibrary.FindAsync` now joins the pooled average.
  - `Shared/Safety/ContactDetails`, the email and link check, extracted from the reflection screen so both can use it.
- **Frontend:** `features/quests/ratings/` holds `RateProjects`, `RatingItem`, `RatingForm` and `StarChoice`, plus the `useRatings`/`useSaveRating` hooks and the `ratingsView` helpers.
- **Tests:**
  - **Unit (805):** the validator (stars, length, contact details, blocked words, digits allowed) and `ContactDetails`.
  - **Integration (369), 26 new:**
    - rate, list, re-rate, and concurrent saves;
    - finished projects only, and other families never shown;
    - 404, 409 and 403/401;
    - every 400 case;
    - comment text never logged;
    - library hiding, ordering (rated 4, then unrated, then a 2.5 average pooled across two families, with 2.0 hidden), interest match still beating rating, and a library copy rating its source.
  - **Playwright `s4.4-parent-rating.spec.ts`:**
    - a family with nothing finished sees no section;
    - a child finishes a whole project through the UI;
    - an email in the comment is refused and nothing is saved;
    - 4 stars saves and survives a reload;
    - Change to 5 stars.
  - Full e2e: 15 of 15.

## Why

The library (S2.4) shares approved Quests between families, but until now it had no signal about which Quests worked. Parents are the right people to judge, because they approved the Quest, they see the evidence (S4.2) and they lived through the project. This closes the loop from the plan: "feeding the library and the eval set". The library part ships now. Exporting the ratings into the eval set is a small script planned for M5, as agreed with Ntsika in the M4 plan.

## How it works

### Data flow

1. **Listing.** `GET /parent/ratings` asks `IFinishedProjects.ListAsync()`, which Missions answers from its assignments with status Completed. The service then:
   - joins the family's ratings;
   - takes titles from `IQuestMissions` and names from `IFamilyChildren`;
   - returns unrated projects first, then newest.
2. **Saving.** `PUT /quests/{questId}/rating` runs these checks in order:
   - the Quest must be in this family, otherwise 404 `quest_not_found`;
   - the fields must be valid, otherwise 400 with fieldCodes;
   - the project must be finished, otherwise 409 `project_not_finished`.

   It then upserts one row per (family, Quest). The row stores `RatedQuestId = LibrarySourceQuestId ?? QuestId`, so a library copy counts for its original. If two saves race, the unique index lets one win, and the loser retries once as an update. That retry is triggered only by a unique violation on that named index.
3. **Library.** `QuestLibrary.FindAsync` is still one SQL query. It LEFT JOINs a grouped average of `QuestRatings` by RatedQuestId, keeps a Quest whose average is missing or above 2.0, and orders by interest count, then `average ?? 3.0`, then newest.

### Key files

| File | Role |
| --- | --- |
| `Modules/Quests/Ratings/QuestRatingService.cs` | The list, the upsert and the check order |
| `Modules/Quests/Ratings/RatingValidator.cs`, `RatingRules` | Stars, the 280-character limit and comment screening |
| `Modules/Quests/Ratings/IFinishedProjects.cs`, `Modules/Missions/FinishedProjects.cs` | "Is this project finished?", owned by Quests and answered by Missions |
| `Modules/Quests/Library/QuestLibrary.cs` | The pooled average, hiding and ordering |
| `frontend/features/quests/ratings/components/RatingForm.tsx` | The form, field errors and save outcomes |

### Domain and safety rules enforced

- **Rule 4 (adult approval):** unchanged. A Quest that is offered again still needs its own adult approval. Ratings only decide which Quests get offered.
- **Minimal data:** comments stay inside the family. Only the average crosses families, and it is used only for ordering and hiding. It is never shown. Comment text is never logged.
- **Comment screening:** blocked words, email addresses and links are refused. Digits are allowed, because adults may write "took 3 sessions".
- **Tenancy:** `QuestRating` is `ITenantOwned`. The one deliberate `IgnoreQueryFilters` is in the library average, where the comment explains why (same reason as D-025). Children can't reach any ratings route.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| `PUT /quests/{id}/rating` (upsert) | `POST /quests/{id}/ratings` (from the plan) | One rating per family per Quest, so saving again replaces it and is idempotent | Changes the route name in the plan. |
| Quests owns `IFinishedProjects`, implemented in Missions | List endpoint in Missions | The rating write and the library need Quests tables; Missions must not read them | One more small interface. |
| Unrated counts as 3.0 | Unrated last, or first | New Quests still get offered, after the clearly good ones | Revisit once there are enough ratings to tune it. |
| Hide when the average is ≤ 2.0, even after one rating | Need a minimum number of ratings first | Simple, and a single unhappy family protects the next one | One harsh rating can bury a fine Quest. Add a minimum count when the pilot has volume. |
| Rate only finished projects | Rate at any time | The parent has seen the whole thing | A parent who gives up halfway can't say so. |

## Known limitations and follow-ups

- **Eval export:** exporting ratings to `backend/evals/quest-set/ratings.csv` is planned for M5.
- **Module cycle:** there is an older namespace cycle between Quests and Missions. `Quests.ApprovalService` uses `Missions.IQuestAssignments`, and Missions uses `Quests.IQuestMissions`. S4.4 doesn't add to it. Suggested follow-up `fix/quests-missions-boundary`: invert the approval call and add a Quests boundary test.
- **Spelled-out contacts:** an address written out in words ("at gmail dot com") still gets through, as with reflections.
- **List speed:** the list parses each finished project's Quest content to get its title. That's fine now; batch it if lists grow.

## How to try it

1. On staging, have a child finish a whole project.
2. As the parent, open **My children**. Under "How did these projects go?", pick stars, add a comment and press **Save**.
3. Press **Change** and pick a different number of stars.
4. To see the library effect, rate a Quest 1 or 2 stars. Another child with the same interests and time choice is no longer offered it.
