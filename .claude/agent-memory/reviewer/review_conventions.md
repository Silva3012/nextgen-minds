---
name: review-conventions
description: Non-obvious review conventions for NextGen Minds slices (write-up timing, test environment, catch-all at worker boundary)
metadata:
  type: project
---

- The slice write-up (`writeup.md`) is written by the Orchestrator AFTER Reviewer APPROVE (ORCHESTRATION.md step 7), so its absence at review time is not blocking.
- Integration tests use WebApplicationFactory's default environment = Development, so Development-only settings (Ai:Provider=Fake, Database:MigrateOnStartup=true) apply in tests unless overridden.
- S2.1 precedent (2026-12-11): a `catch (Exception)` at a BackgroundService job boundary (log ids only, mark the job Failed, keep the loop alive) was accepted as the worker equivalent of the global exception handler. Expect the same shape in later workers.
- Quest validator only accepts ageBand "9-12" (SchemaStructureRule); child bands (9-10, 11-12) live in Families. Watch S2.4 matching (D-025).

**Why:** learned while reviewing S2.1. **How to apply:** don't flag these as defects; do flag deviations from them.

S2.2 additions (2026-12-11):
- `useEffect` used only for `router.replace` (signed-out / ready redirects) is accepted; the rule bans useEffect for data *fetching*.
- Child pages fetch on the client (cookie-bound child session via `browserApi` + TanStack Query), so whole-page client components like `QuestReview` follow the S2.1 precedent.
- Accepted: regenerate's 202 body is `{ id }` (shared `QuestRequestCreated` DTO), not `requestId`.
- `QuestParser` checks `schemaVersion` inside the JSON, not the `StoredQuest.SchemaVersion` column; fine while only v1 exists. Flag when a v2 reader arrives (D-023).
- Daily-limit count runs outside any transaction (S2.1 and S2.2), so concurrent requests can go one over the limit. Known and non-blocking.

S2.1b additions (2026-12-11):
- Frontend aliases API types from `lib/api/schema.d.ts` (`components["schemas"]["X"]`) in every feature; a hand-written duplicate (e.g. `type Interest = {key,label}`) is a BLOCKING breach of "no hand-written API types".
- Merged-in slices: check the schema.d.ts merge diff is purely additive vs the first parent (CI diffs regenerated client).
- No deterministic rule checks evidencePrompt subject (child's face/body); only the prompt + safety review + adult approval. Sport/Dance/Fashion interests raise the risk; revisit in M3 evidence.

S2.4 additions (2026-12-11):
- Cross-family reads are allowed only in `Modules/Quests/Library/QuestLibrary.cs` (D-025); `TenantFilterBypassTests` allow-lists IgnoreQueryFilters files. A new bypass elsewhere needs a decision + allow-list entry.
- `libraryQuestId` (the other family's Quest id) in the match offer is accepted by the brief; family/child/request ids are not.
- Recurring e2e smell: debug `page.screenshot` to /tmp left in specs, and `isVisible()` (non-waiting) used in polls/loops right after a click. Flag both.
- Frontend: offers/results from a TanStack mutation copied into `useState` breach "never copy server data into useState"; derive from `mutation.data`/`variables`, clear with `reset()`.

S2.4 re-review (2026-12-11):
- Accepted fix shapes: `DailyRequestLimit` shared by request + library paths; unique-violation catch narrowed by `ConstraintName` const; derived offer from `match.data`/`match.variables` with `match.reset()`.
- e2e `generateNewProject` waits on the `/quest-library/match` response (200 = offer); it would hang if a caller typed a "noticed" idea (no match call). Watch new callers.
- Integration suite has an intermittent single failure (~1 in 4 runs, passes on rerun); treat as pre-existing flake unless it repeats on the same test.

S3.1 additions (2026-12-14):
- Missions reads Quest content only via `IQuestMissions` (Quests/QuestMissions.cs); `MissionsModuleBoundaryTests` (unit) greps Missions/ for quests tables. Sharing the `Quests.Model.Pillar` enum in Missions DTOs was accepted.
- Accepted concurrency shape: user transaction (no EnableRetryOnFailure) + interpolated `ExecuteSqlAsync` `INSERT … ON CONFLICT DO NOTHING` + `ExecuteUpdateAsync`; Read Committed is enough because the unique index serialises double taps.
- Child policy without a child session returns 401 (not 403) — consistent across child endpoints.
- AI-generated mission keys have no max length in quest.v1 schema while `MissionProgress.MissionKey` is varchar(100): flagged non-blocking; watch S3.2 evidence keyed by mission.
- e2e: `childLogsIn` / approve-as-parent are still copy-pasted per spec (not in helpers.ts); suggest moving them, non-blocking.

S3.2 additions (2026-12-14):
- Accepted SAS shape (D-028): account-key SAS, upload `cw` 5 min one blob `{familyId}/{assignmentId}/{evidenceId}`, read `r` 5 min; Azurite CORS set by the API only when `Evidence:CorsOrigins` is set (Development). Residual gap flagged non-blocking: `w` lets the upload link overwrite a Ready blob for up to 5 min after confirm (bypasses confirm checks); suggested Create-only SAS.
- Missions owns `IMissionEvidence` (Finish rule), Portfolio implements it and calls `IMissionLookup`; `PortfolioModuleBoundaryTests` greps that Missions never mentions `Modules.Portfolio`. Keep this direction in M4.
- Portfolio's `ReflectionScreen` reuses `Quests.Requests.NoticedTextScreen` (concrete class across modules) — flagged non-blocking; watch for more cross-module concrete reuse.
- Evidence limits/confirm/delete run without a transaction (over-by-one and "last item deleted twice" races possible); same non-blocking stance as the daily limit.
- Azurite image is unpinned in CI and Testcontainers; suggest pinning.
- appsettings.Development.json was once overwritten by the backend agent (fixed in 38ff49c); always diff it against develop.

S3.3 additions (2026-12-14):
- QuestParser reads v1 and v2 (CurrentSchemaVersion=2). The shared IQuestValidator is also used by QuestLibraryService to re-check v1 library candidates, so a "must be current version" check belongs in the generation path (pipeline / RequestFidelityCheck), never in the shared validator.
- Flagged BLOCKING in S3.3: generation pipeline accepted schemaVersion 1 drafts (no coach questions); tests used `ScriptedQuestGenerator.AnswerWithSchemaV1()` to make v1 Quests through the pipeline. Check the fix and that v1 test rows are seeded directly.
- Coach fallback lives in Quests (`CoachFallback.For(mission)`), applied in QuestMissions, ApprovalMapper, QuestViewMapper; blank stored question also falls back. Accepted placement.
- Safety review stays v2 (reviews the whole Quest JSON, item 10 covers personal data). Accepted.
- Provider schema (QuestOutputSchema) strips maxLength/pattern; MissionKeyRule enforces key format. Accepted.
- Known rule gaps (non-blocking): yes/no openers miss negative contractions ("isn't", "don't") and lead-ins ("So, is..."); personal-detail scan misses "photo of yourself" (regex word boundary), "your house", other people's names; English-only lists and fallbacks.

S3.3 re-review (2026-12-14):
- Accepted fix: `RequestFidelityCheck` (generation path only) rejects non-current schemaVersion with `schema.unsupportedVersion`; shared validator untouched. Integration tests make v1 rows via `QuestRequestApiFixture.MakeSchemaV1Async` (SQL update of a stored Quest). Expect the same pattern for future schema bumps.
- Coach open rule skips exactly one leading filler word; "So now can you...?" passes by design (documented limitation).

S4.3 additions (2026-12-15):
- Portfolio reads all of a child's assignments via `IMissionHistory.GetProjectsForChildAsync` (one query + one IQuestMissions per distinct Quest); accepted shape.
- PDF: sync QuestPDF render in the request accepted by the brief; limits live in `PortfolioPdfLimits` (20 projects, 60 photos, 2 MB/photo, 40 MB budget, 4 parallel downloads). No cross-request render cap yet: flagged non-blocking, revisit before launch.
- QuestPDF gotcha: `Image.FromBinaryData` objects are "shared" and NOT disposed by the document (finalizer warning path); prefer `.Image(byte[])` inside Compose. Flagged non-blocking in S4.3.
- `PdfSettings.Apply()` (Community licence, ThrowOnMissingTextGlyphs=false) runs inside AddPortfolioModule.

S4.4 additions (2026-12-15):
- Quests owns `IFinishedProjects` (Quests/Ratings), Missions implements it (`Missions/FinishedProjects.cs`). Accepted direction. Pre-existing cycle: `Quests/Approval/ApprovalService` uses `Missions.IQuestAssignments`; no Quests→Missions boundary test exists yet. Suggested as follow-up.
- QuestLibrary now LEFT JOINs a grouped `QuestRatings.IgnoreQueryFilters()` average (same allow-listed file). Only RatedQuestId + avg leave the subquery.
- Flagged BLOCKING: hand-written view type mirroring a DTO (`RatableProject` in ratingsView.ts) — fix shape `Omit<Dto,"stars"> & { stars: Stars | null }`. Other features convert `number | string` at render instead.
- Unique-violation catch without `ConstraintName` (QuestRatingService) flagged non-blocking (only other unique is a random-Guid PK); precedent files: ChildrenService, QuestLibraryService, CheckWorkService.

S5.1 additions (2026-12-18):
- Usage events: `IUsageEvents.RecordAsync` (Insights) calls SaveChanges on the caller's request DbContext, inside the caller's transaction where one exists (Approve/Reject, MissionPlayer, Evidence confirm). Accepted shape. Its log line + metric fire before the caller commits (non-blocking).
- `AiCallCorrelation` (AsyncLocal in Shared/Ai) tags AiCallLogs.QuestRequestId; accepted because AI-facing types (QuestRequest, AiCallRecord) are pinned to hold no ids.
- Client IP: own middleware `UseForwardedClientIp` (rightmost public XFF entry, `Proxy:TrustForwardedFor` true in base appsettings, false in Development); framework ForwardedHeaders never shipped on develop. Cookies use SecurePolicy.Always outside Dev, so nothing relies on forwarded scheme.
- Upload sweeper uses an exception *filter list* (DbException, RequestFailedException, ...) and lets other exceptions stop the host — deliberate deviation from the S2.1 worker catch-all; flagged non-blocking.
- `PendingUploadCleanup.cs` is on the TenantFilterBypassTests allow-list.

S5.3 additions (2026-12-20):
- Library seed: system owner family (fixed ids in `Families/LibraryOwner.cs`, no adult/child row) owns seeded originals; Quests calls `ILibraryOwner`. Seeder (`Quests/Library/Seed/QuestLibrarySeeder.cs`) is on the TenantFilterBypassTests allow-list; flagged BLOCKING that this needs a recorded decision (extends D-025) like earlier bypasses got D-031.
- Seed ids = SHA-256 of re-serialised Quest content: a Quest model/serializer change would re-seed duplicates (flagged non-blocking).
- Infra: `environmentSettings` map in `infra/main.bicep`; staging names unchanged by inspection (no az/bicep CLI in the sandbox to build). Production rollback = re-run an old Deploy production run; GitHub refuses re-runs older than 30 days (flagged).
- Slice folders may lack handoff/QA files at review time; the caller relays QA results.
