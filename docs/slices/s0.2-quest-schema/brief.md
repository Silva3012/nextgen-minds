# Brief — S0.2 Quest schema and validator

| | |
| --- | --- |
| Branch | `feature/s0.2-quest-schema` |
| Milestone | M0 |
| Depends on | S0.1 (merged) |
| Relevant decisions | [D-001](../../decisions/D-001-modular-monolith.md), [D-005](../../decisions/D-005-ai-output-handling.md), [D-006](../../decisions/D-006-four-pillars.md), [D-014](../../decisions/D-014-engineering-standards-and-frontend-tests.md) |
| Design screen | n/a (backend only) |

**User story:** As Ntsika (building the generator), I can hand any Quest JSON to `QuestValidator` and get back either
a valid `Quest` or a list of machine-readable reasons, so that the generator in S0.3 can retry with those reasons and
no unsafe or incomplete Quest can ever reach a child.

> Started 2026-12-04 while S0.1b (PR #5) waits on Azure setup. Independent of PR #5: no infra, workflow or Dockerfile changes.

## Acceptance criteria
- The Quest v1 model (see "Reference: Quest schema (v1)" in `docs/IMPLEMENTATION_PLAN.md`) exists as C# records in the Quests module.
- A JSON Schema for Quest v1 is generated from those records and committed at `backend/schemas/quest.v1.schema.json`; a test fails if the committed file drifts from the records.
- `QuestValidator` takes raw JSON text and returns a `Result` with either the parsed `Quest` or every failure as `{ code, message, path }`. Codes are stable strings (the retry prompt in S0.3 will use them).
- Each of the 8 validation rules is its own `IQuestRule` class registered in DI (open/closed): adding a rule is adding a class.
- Every rule has unit tests with at least one passing and one failing fixture; a full valid fixture ("Juice Lab") passes all rules.
- `dotnet build backend`, `dotnet format backend --verify-no-changes` and `dotnet test backend` pass.

## Backend part
Location: `backend/src/NextGenMinds.Api/Modules/Quests/` (`Model/` for the records, `Validation/` for parser, validator and rules), plus a `Result` type in `Shared/` if none exists yet.

**Parsing (rule 1, schema):** strict `System.Text.Json` deserialisation (unknown properties rejected, required members
required, nullable annotations respected, enums as strings) plus `schemaVersion == 1`. The JSON Schema is exported with
the built-in `JsonSchemaExporter`. **No new NuGet package**: we don't add a JSON-Schema validator library; strict
deserialisation of the same records enforces the same shape. The exported file is the contract the LLM's structured
output will use in S0.3.
Structural checks that a schema can't express (mission keys unique, `order` runs 1..n, positive minutes/sessions,
non-empty lists) belong to rule 1 too.

**Rules (deterministic, one class each):**
1. Schema + supported `schemaVersion` (above).
2. Pillars: ≥ 1 mission each of Create, Discover, Engineer, Build; exactly one `Show` mission and it is last by `order`.
3. Materials: every `materials[].item` is on the household allowlist (normalised: lower case, trimmed, simple plural);
   `estimatedTotalCostZar` ≤ R50.
4. Blocked activities: no blocked term (open flame, heating, stove, mains electricity, chemicals beyond kitchen basics,
   meeting strangers, online purchases) anywhere in the Quest text; "knife" is allowed only if an `adultSteps` entry
   covers it.
5. Food: a Quest that involves food (interests or text) must have a `safetyNotes` entry about allergies.
6. Time: each mission's minutes ≤ `minutesPerSession`; missions, packed in order into sessions, fit in `sessions`.
7. Reading level: every step ≤ 25 words and every sentence ≤ 15 words (limits in options).
8. Language: child-facing text matches `language` (`en` | `xh`), by a deterministic function-word check (no AI call).

Rule data (allowlist, blocked terms, food terms, function-word lists) lives in versioned data files in the module, not
scattered in code; numeric limits (R50, word limits) come from options with `ValidateOnStart()`. These are v1 values
for Ntsika to tune.

## Contract
No HTTP endpoint in this slice. The public surface other modules/S0.3 will use:
- `IQuestValidator.Validate(string json) → Result<Quest>` where failure carries `IReadOnlyList<QuestValidationError>`
  (`Code`, `Message`, `Path`).
- `backend/schemas/quest.v1.schema.json`.

## Frontend part
None.

## Tests
- Unit tests per rule: passing and failing fixtures, asserting the exact error `code`.
- Fixtures as JSON files under `backend/tests/NextGenMinds.UnitTests/Quests/Fixtures/`.
- Schema drift test; parser rejects unknown properties, missing required fields, wrong enum values, unsupported version.
- Domain rule 2 (four pillars + Show) is covered explicitly.

## Out of scope
- Generator, safety review, prompts, AI call log (S0.3). Eval runner (S0.4).
- Persistence of Quests, migrations, endpoints, UI.
