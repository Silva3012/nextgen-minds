# Brief — S2.1 Child asks for a Quest

| | |
| --- | --- |
| Branch | `feature/s2.1-request-quest` |
| Milestone | M2 — Generate and approve Quests (plan approved 2026-12-11) |
| Depends on | M1 (done), S0.3 pipeline |
| Relevant decisions | [D-010](../../decisions/D-010-llm-provider.md), [D-017](../../decisions/D-017-shared-result-shape.md), [D-022](../../decisions/D-022-field-error-codes.md), [D-023](../../decisions/D-023-quest-storage.md), [D-024](../../decisions/D-024-ai-cost-limits.md), [D-025](../../decisions/D-025-quest-library-sharing.md) |
| Design screen | 4 — Pick interests (`docs/design/screens/04-pick-interests.html`); the language toggle is out of scope (English only) |

**User story:** As a child, I pick what I'm into, press "Generate my project", and see my project being made and then ready, so that I get a project that fits me.

## Acceptance criteria
- A logged-in child (Child policy) opens "New project", picks 1–3 interests from the fixed list (Football, Music, Animals, Food, Fashion, Gaming, Space, Nature) and/or types "something you noticed" (optional, short), keeps or changes sessions and minutes, and presses "Generate my project".
- At least one interest or a noticed text is required. The noticed text is checked against the Quest blocked-activity terms (the same data as `BlockedActivitiesRule`) **before** any AI call; a blocked word gets a kind field error (`fieldCodes.noticed = "noticed_not_allowed"`), and nothing is queued.
- The API answers `202` with the request id. A background worker runs `IQuestGenerationPipeline` (which already makes up to 3 attempts). Status moves `Queued → Generating → Ready` (a Quest is stored, D-023, status `Draft`) or `Failed` (pipeline failure code stored; the child sees one friendly sentence, never the reasons).
- The child's page checks the status until it is `Ready` or `Failed`. Ready shows "Your project is ready!" (the review page itself is S2.2). Failed shows a friendly message and "Try again".
- Requests that are `Queued` or `Generating` when the API restarts are picked up again on startup (Generating → back to Queued).
- **Limits (D-024):** a child's 6th request in one UTC day → `429` with `code: daily_limit_reached`. When this UTC month's total `AiCallLog` cost ≥ `QuestLimits:MonthlyCostCapUsd` → `429` with `code: monthly_cap_reached`. Both checked before queuing; both shown kindly.
- **Rule 8:** every AI call is stored in `insights.AiCallLogs` (purpose, prompt version, model, tokens, cost, latency, outcome, rejection codes, time). No prompt text, reply text or child data.
- A child sees only their own requests: another child's (same or other family) request id → 404. Adults can't create requests (Child policy).
- No child name or id ever reaches the prompt (keep `QuestRequest` free of identifiers, as today).

## Backend part
- **Quests module, `quests` schema:**
  - `QuestRequest` entity (name it so it doesn't clash with the existing pipeline `Generation.QuestRequest` record — e.g. `QuestRequestRecord` or rename the record): Id, FamilyId (ITenantOwned), ChildId, Interests (picked keys), NoticedText (nullable), `UsedFreeText` flag (D-025), Sessions, MinutesPerSession, Status, FailureCode (nullable), QuestId (nullable), CreatedAt, UpdatedAt.
  - `Quest` entity per D-023: Id, FamilyId, ChildId, QuestRequestId, Status (`Draft` for now), AgeBand, Interests, `SchemaVersion`, Content `jsonb`, CreatedAt. Name the entity so it doesn't clash with `Model.Quest` (the parsed Quest).
  - One migration.
- **Endpoints (Child policy):** `POST /quest-requests` `{ interests: string[], noticed?: string, sessions: int, minutesPerSession: int }` → 202 `{ id }` | 400 (D-022 field codes) | 429 (`code`). `GET /quest-requests/{id}` → `{ id, status, questId?, failureMessage? }` | 404. Validate sessions/minutes with the same bounds the validator uses (read `QuestRulesOptions`); defaults on the page are 6 sessions × 45 minutes (screen 4). The interest keys are a fixed server-side list; the prompt receives the display words.
- **Worker:** `Channel<Guid>` + `QuestGenerationWorker : BackgroundService`, a new DI scope per job, `CancellationToken` through. Requeue unfinished requests on start. Never let one failed job stop the worker (log with ids only, no child data).
- **AiCallLog (rule 8):** new Insights module with `insights.AiCallLogs` and a DB-backed `IAiCallLogger` (the pipeline is a singleton: use `IServiceScopeFactory`/`IDbContextFactory`, and make the logger async with a cancellation token if needed). Keep the current `LoggerAiCallLogger` only if the evals runner still needs it (it has no database). Insights exposes a small public interface (e.g. monthly cost total) that Quests calls; Quests doesn't query Insights' table directly.
- **Limits:** `QuestLimitsOptions` (`RequestsPerChildPerDay` = 5, `MonthlyCostCapUsd`), options pattern + `ValidateOnStart`, `TimeProvider` for "today" and "this month".
- **Fake generator for local use and tests:** a config switch (e.g. `Ai:Provider = Fake`) that registers a generator/reviewer returning a known valid Quest, so the app runs end to end without an Anthropic key. Default to Fake in `appsettings.Development.json` only when no key is set (or simply Fake in Development; say which you chose). Never Fake in staging.
- **Staging key:** staging must use the real generator. Add an `Anthropic--ApiKey` Key Vault secret reference to the API container app in Bicep (follow how the DB password is wired), set `QuestLimits__MonthlyCostCapUsd=5`, and give the exact PowerShell command for Ntsika to put the key in Key Vault (in the handoff, for the write-up). Don't run anything against Azure.

## Frontend part
- Child area route for "New project" (screen 4), linked from the child home/nav. Interest chips (toggle buttons with `aria-pressed`, max 3), "Or something you noticed" text field, sessions summary with "Change" (sessions + minutes), "Generate my project".
- After 202, go to a "making your project" page for that request id. `useQuestRequestStatus` (TanStack Query `refetchInterval` while Queued/Generating, stops on Ready/Failed). Ready: "Your project is ready!" Failed: friendly message + "Try again". Limit errors: kind messages ("That's all the new projects for today. Come back tomorrow!").
- Copy for 9–12-year-olds. Tokens only, 44 px targets, loading/empty/error states.
- Regenerate the API client.

## Tests
- Integration (fake generator): Queued → Generating → Ready with a stored Quest; pipeline failure → Failed with the code and a friendly message; requeue on startup; daily limit 429; monthly cap 429 (seed `AiCallLogs`); blocked noticed text 400 with field code and nothing queued; other child's request 404; adult can't POST; AiCallLog rows written with no child data.
- Unit: limit calculations (UTC day/month boundaries with `TimeProvider`), noticed-text screening.
- Vitest: status polling hook / status → view mapping, interest picker max-3 logic.
- The S1.6 smoke test must still pass. (Adding the Quest request to the e2e flow is optional; only if it stays fast with the fake generator.)

## Out of scope
- The Quest review page, regenerate and send to parent (S2.2). Parent approval (S2.3). Library reuse (S2.4). Language toggle / isiXhosa.
