# Brief — S4.4 Parent rates a Quest

| | |
| --- | --- |
| Branch | `feature/s4.4-parent-rating` |
| Milestone | M4 — Portfolio and progress |
| Depends on | S4.3 (merged) |
| Relevant decisions | [D-025](../../decisions/D-025-quest-library-sharing.md), [D-026](../../decisions/D-026-library-age-band.md) |
| Design screen | none (parent area; reuse the Approvals / Check work card style) |
| New dependencies | none |

**User story:** As a parent, after my child finishes a project I give it 1–5 stars and an optional comment, so good Quests are offered more often from the library and poor ones stop being offered.

## Acceptance criteria
- **Where:** on the parent "My children" page (`/parent`), a section "How did these projects go?" lists the family's **finished** projects (assignment Completed) that the parent hasn't rated yet: child name, project title, finished date, 1–5 star choice (real radio inputs, labelled "1 star" … "5 stars", 44 px targets), optional comment (≤ 280 chars), **Save**. After saving, the item leaves the list. Hidden when there is nothing to rate. Also show already-rated projects compactly ("You gave Juice Lab 4 stars") with **Change** — keep it simple; one list with state is fine.
- One rating per family per Quest (the assignment's Quest); saving again replaces it (upsert, idempotent). Only adults; a child session/kid mode is refused like other parent routes.
- Only finished projects of the parent's own family can be rated: other family → 404 `quest_not_found`; not finished → 409 `project_not_finished`; stars outside 1–5 → 400 with fieldCodes; comment > 280 → 400.
- Comment screened with the shared `BlockedTermScreen` (blocked terms) and refused if it contains an email address or a link (it may feed the eval set later). Digits allowed (adults may write "took 3 sessions").
- **Library:** ratings count for the **original** Quest (a library copy rates its source: `LibrarySourceQuestId ?? Id`), pooled across families. `QuestLibrary.FindAsync`:
  - never offers a Quest whose average is ≤ 2.0 (with ≥ 1 rating);
  - orders by matching interests (as now), then by average rating (unrated counts as 3.0, i.e. between "ok" and "good"), then by newest as now.
- Ratings never reach children and no parent sees another family's comments.

## Backend part
- **Module:** ratings belong to **Quests** (they rate a Quest and feed the library). Table `quests.QuestRatings`: Id, FamilyId (ITenantOwned), QuestId (the family's own Quest row), RatedQuestId (`LibrarySourceQuestId ?? QuestId`, stored for the library aggregate), Stars (1–5), Comment (text, nullable), CreatedAt, UpdatedAt, RatedByUserId. Unique (FamilyId, QuestId). One migration.
- "Is this project finished?" lives in Missions (assignments). Quests must not reference Missions (Missions already depends on Quests via `IQuestMissions`). Use dependency inversion as in S3.2: Quests owns a small interface (e.g. `IQuestCompletion` — "is there a Completed assignment for this Quest in this family?" and "list finished projects to rate"), implemented in Missions. Or put the list endpoint in Missions and only the write + library in Quests — choose the cleanest and explain.
- Endpoints (Adult policy):
  - `GET /parent/ratings` → `[{ questId, childName, questTitle, finishedAt, stars | null, comment | null }]` finished projects of the family, unrated first, then newest.
  - `PUT /quests/{questId}/rating` `{ stars, comment? }` → 204 | 400 | 404 `quest_not_found` | 409 `project_not_finished`. (The plan said `POST /quests/{id}/ratings`; PUT fits upsert-one-per-family better — explain.)
- Library query: add the average via a grouped subquery/join over `QuestRatings` with `IgnoreQueryFilters()` (it is cross-family by design, like the library itself — same justification as D-025), filter `avg > 2` when rated, order as above. Keep it one SQL query; add an index on `RatedQuestId`.
- Logging: ids only, never comment text.

## Frontend part
- Regenerate the client. `features/quests/ratings/` (or `features/ratings`) with a `RateProjects` section on `/parent` (client leaf for the form, TanStack mutation, invalidate the list). Star radios styled as pills/stars using tokens; error messages from fieldCodes; loading/empty/error states (empty = section hidden). Plain adult copy.

## Tests
- Unit: rating validation (stars bounds, comment length/screen), library ordering/filter helper if pure.
- Integration: rate a finished project → 204, listed with stars; re-rate replaces; unfinished → 409; other family → 404; child session refused; blocked term / email / link comment → 400; library: Quest averaging ≤ 2 is not offered, higher-rated offered before lower-rated and unrated between; library copy's rating counts for its source.
- e2e: child finishes a project → parent on My children sees "How did these projects go?", picks 4 stars, writes a comment, Saves → item shows as rated. Keep all specs green.

## Out of scope
Exporting ratings into `backend/evals/quest-set/ratings.csv` (a script in M5 — Ntsika was told), rating before a project is finished, children rating, showing averages to parents, moderation UI for comments.
