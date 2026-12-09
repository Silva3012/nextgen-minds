# Brief — S0.3 Generation pipeline

| | |
| --- | --- |
| Branch | `feature/s0.3-generation-pipeline` |
| Milestone | M0 |
| Depends on | S0.2 (merged); D-010 accepted in PR #12 |
| Relevant decisions | [D-004](../../decisions/D-004-background-generation.md), [D-005](../../decisions/D-005-ai-output-handling.md), [D-010](../../decisions/D-010-llm-provider.md) (Anthropic API, Claude Haiku 5.5), [D-017](../../decisions/D-017-shared-result-shape.md) (Proposed) |
| Design screen | n/a (backend only) |

**User story:** As Ntsika, I can run one console command with a Quest request (interests, sessions, minutes) and get
back a Quest that passed the S0.2 validator and an AI safety review, with tokens, cost and latency logged for every
AI call, so that M2 can put the same pipeline behind the child's "make me a Quest" button.

Scope note: Quests are English only for now (Ntsika, 2026-12-09). The v1 schema still accepts `"xh"`; the generator
always asks for `"en"`.

## Acceptance criteria
- `IQuestGenerator`, `ISafetyReviewer` and `IAiCallLogger` exist in `Shared/Ai` (abstractions) with an Anthropic
  implementation of the first two. Model id, effort, max tokens, timeout and prices come from options
  (`Ai:Anthropic`) with `ValidateOnStart()`; the API key comes from user-secrets / environment, never from a committed file.
- Prompts are versioned files: `backend/prompts/quest-generator/v1.md`, `backend/prompts/safety-review/v1.md`.
  The prompt version is logged with each call. The generator prompt is built from the validator's own rule data
  (allowlist, blocked terms, limits), as in the D-010 spike.
- Generation uses JSON-schema structured output with `backend/schemas/quest.v1.schema.json`.
- Pipeline (`QuestGenerationPipeline` in the Quests module): generate → `QuestValidator` → if invalid, retry with the
  error codes and messages (max 3 attempts in total) → safety review of the valid Quest → result.
  Outcomes are a `Result`: a safe, valid `Quest`, or a failure with a stable code
  (`generation.invalidAfterRetries`, `generation.unsafe`, `generation.providerFailed`) and the reasons.
- Safety review is a second model call with its own prompt and a small JSON verdict (`safe`, `concerns[]`).
  A Quest with concerns is not returned as a success.
- Every model call (both kinds, every attempt, failures and timeouts included) goes through `IAiCallLogger` with:
  purpose, prompt version, model, input/output tokens, cost (USD, from configured prices), latency, outcome.
  v1 implementation: structured `ILogger` entries (message templates). No child data, prompts or keys in the logs.
- A request never carries a child's name or other identifiers: `QuestRequest` has interests, sessions,
  minutesPerSession, ageBand only.
- A console tool (`backend/tools/NextGenMinds.GenerateQuest`) runs the pipeline once and prints the Quest and the call log.
- A timed-out or failed provider call counts as a failed attempt; it never crashes the pipeline.
- Unit tests with a fake `IQuestGenerator` / `ISafetyReviewer` (no network): pass first time; pass after a retry with the
  reasons fed back; fail after 3 invalid attempts; unsafe verdict; provider failure; every call logged.
- `dotnet build backend`, `dotnet format backend --verify-no-changes`, `dotnet test backend` pass. CI makes no real AI calls.

## Backend part
- `Shared/Ai/`: `IQuestGenerator`, `ISafetyReviewer`, `IAiCallLogger`, `AiCallRecord`, prompt loading, options.
- `Shared/Ai/Anthropic/`: Anthropic implementations using the official `Anthropic` NuGet package 13.18.0 (approved by Ntsika 2026-12-09).
- `Modules/Quests/Generation/`: `QuestRequest`, `QuestGenerationPipeline`, `QuestGenerationError` codes, DI registration in `QuestsModule`.
- `backend/prompts/`: the two v1 prompts, copied to the build output.
- No endpoint, no database table in this slice.

## Contract
No HTTP endpoint. Public surface for M2 (S2.1 worker): `IQuestGenerationPipeline.GenerateAsync(QuestRequest, CancellationToken) → Result<Quest, QuestGenerationFailure>`.

## Frontend part
None.

## Tests
Unit tests listed above. A manual check by Ntsika with a real key: one console run returns a safe, valid Quest and logs both calls.

## Out of scope
- Persisting `AiCallLog` to the database (the Insights module and EF migrations start in S1.1; the logger interface is
  ready for a DB-backed implementation then).
- The background worker, `QuestRequest` entity and endpoints (S2.1). The eval runner (S0.4). Library reuse (S2.4).
- isiXhosa and any other language.
