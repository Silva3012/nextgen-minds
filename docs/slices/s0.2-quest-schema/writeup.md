# S0.2 — Quest schema and validator

| | |
| --- | --- |
| Milestone | M0 |
| Branch / PR | `feature/s0.2-quest-schema` / see the PR into `develop` |
| User story | As Ntsika (building the generator), I can hand any Quest JSON to `QuestValidator` and get back either a valid `Quest` or a list of machine-readable reasons, so that the generator can retry with those reasons and no unsafe or incomplete Quest reaches a child. |
| Relevant decisions | [D-005](../../decisions/D-005-ai-output-handling.md), [D-006](../../decisions/D-006-four-pillars.md), [D-014](../../decisions/D-014-engineering-standards-and-frontend-tests.md); raised: [D-017](../../decisions/D-017-shared-result-shape.md) (Proposed) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S0.1 |

## What was built

- **User-visible:** nothing on screen yet. This is the gate every AI-made Quest will pass through from S0.3 on.
- **Backend:**
  - The Quest v1 model as C# records: `Quest`, `Mission`, `Material`, `ShowPlan`, and the enums `Pillar` (Create, Discover, Engineer, Build, Show) and `QuestLanguage` (`en`, `xh`).
  - `QuestParser`: strict JSON parsing of raw model output.
  - `QuestValidator` (behind `IQuestValidator`): parses, then runs every rule and returns all failures together.
  - Eight rules, one `IQuestRule` class each, registered by `AddQuestsModule(configuration)` in `Program.cs`.
  - `backend/schemas/quest.v1.schema.json`: the JSON Schema exported from the records (draft 2020-12, `additionalProperties: false`, `schemaVersion` const 1).
  - Rule data in versioned embedded files (`Validation/Data/*.v1.json`); numeric limits in `QuestRulesOptions` (`Quests:Rules`, validated on start).
  - A shared `Result<TValue, TError>` in `Shared/Outcomes` (shape proposed in D-017).
- **Frontend:** none.
- **Tests:** 182 unit tests, all green, plus the 5 existing integration tests.
  - Per-rule tests with passing and failing cases asserting the exact error code.
  - 42 end-to-end cases through the real DI registration (`QuestValidatorEndToEndTests`), including a Quest that breaks several rules at once.
  - A schema drift test that fails if the committed schema no longer matches the records.
  - A full valid "Juice Lab" fixture (and an isiXhosa version) that passes everything.

## Why

D-005 says model output is untrusted input: the generator returns JSON, deterministic C# checks it, failures go back to
the model as reasons (up to 3 tries), then a safety review and adult approval follow. This slice is that deterministic
layer, and it comes before the generator (S0.3) so the generator has a fixed target and a test bar from day one.
It enforces domain rule 2 (four pillars plus a final Show, D-006) and the deterministic part of rule 4 (no Quest
reaches a child without validation). Plan entry: "S0.2 Quest schema and validator" in `docs/IMPLEMENTATION_PLAN.md`.

## How it works

### Data flow

```mermaid
sequenceDiagram
  participant G as Generator (S0.3)
  participant V as QuestValidator
  participant P as QuestParser
  participant R as IQuestRule x8
  G->>V: Validate(json)
  V->>P: Parse(json)
  alt JSON wrong shape or schemaVersion != 1
    P-->>V: schema.* error
    V-->>G: Failure([schema errors])
  else parsed
    P-->>V: Quest
    V->>R: Evaluate(quest) for each rule
    R-->>V: errors (code, message, path)
    V-->>G: Success(quest) or Failure(all errors)
  end
```

1. **Parse.** `QuestParser` uses System.Text.Json with strict options: unknown or duplicate properties fail, required
   members must be present, non-nullable values can't be `null`, enums only as strings. Then `schemaVersion` must be 1.
   If parsing fails, only the schema error is returned, because the other rules need a parsed Quest. System.Text.Json
   stops at the first JSON error, so this step reports one error, with its path (e.g. `missions[0].pillar`).
2. **Rules.** Each rule gets the parsed `Quest` and returns zero or more `QuestValidationError(Code, Message, Path)`.
   The validator collects them all, so one retry can fix everything at once.
3. **Result.** `Result<Quest, IReadOnlyList<QuestValidationError>>`. Codes are stable strings the S0.3 retry prompt will quote.

### The eight rules

| # | Rule class | Checks | Codes |
| --- | --- | --- | --- |
| 1 | parser + `SchemaStructureRule` | JSON shape, `schemaVersion` 1; mission keys unique, `order` runs 1..n, positive numbers, no negative costs, no empty lists or blank text, `ageBand` is `9-12` | `schema.*` |
| 2 | `PillarCoverageRule` | ≥ 1 mission each of Create, Discover, Engineer, Build; exactly one Show, last by `order` | `pillars.missing`, `show.notExactlyOne`, `show.notLast` |
| 3 | `MaterialsRule` | every material on the household allowlist (76 items, case-insensitive, last word singularised); total ≤ R50 | `materials.notAllowed`, `cost.overLimit` |
| 4 | `BlockedActivitiesRule` | no blocked term (fire, heat, mains electricity, chemicals, strangers, online buying) in any text except `safetyNotes` (64 entries, with s/es/ed/ing endings); a knife only if an adult step covers cutting | `activity.blocked`, `activity.knifeWithoutAdult` |
| 5 | `FoodAllergyRule` | a Quest that mentions food (52 food words, in interests or text) has a safety note containing "allerg" | `food.missingAllergyNote` |
| 6 | `TimeRule` | each mission fits one session; missions packed greedily in `order` fit in `sessions` | `time.missionTooLong`, `time.sessionsExceeded` |
| 7 | `ReadingLevelRule` | steps ≤ 25 words; sentences in steps, evidence prompts and the driving question ≤ 15 words | `reading.stepTooLong`, `reading.sentenceTooLong` |
| 8 | `LanguageRule` | child-facing text matches `language`, by the share of common function words (English ≥ 0.15, isiXhosa ≥ 0.05, and higher than the other language) | `language.mismatch` |

How the blocked-term match works: text is Unicode-normalised (NFKC) with invisible format characters removed (zero-width
space, soft hyphen); `-`, `_`, `/` and dashes become spaces; each term must sit on word boundaries and may carry an
`s`, `es`, `ed` or `ing` ending. So "flames", "ovens", "plug-in" and "st­ove" are caught, while "firefly" and
"gaslight" pass. The NFKC/format-character clean-up applies to every rule's text handling, which also makes word counts
and the language check more robust; that change is deliberate.

### Key files

| File | Role |
| --- | --- |
| `backend/src/NextGenMinds.Api/Modules/Quests/Validation/QuestValidator.cs` | Entry point: parse, run rules, collect errors |
| `.../Validation/QuestParser.cs`, `QuestJson.cs` | Strict JSON options and parsing |
| `.../Validation/Rules/*.cs` | One class per rule |
| `.../Validation/Data/*.v1.json` | Allowlist, blocked terms, food terms, function words |
| `.../Validation/QuestRulesOptions.cs` | R50 cap and word limits (`Quests:Rules` in appsettings) |
| `.../Validation/QuestErrorCodes.cs` | Every error code in one place |
| `.../Validation/TextAnalysis.cs`, `QuestText.cs` | Normalising, word/sentence splitting, which text each rule reads |
| `.../Modules/Quests/QuestsModule.cs` | DI registration (`AddQuestsModule`) |
| `backend/schemas/quest.v1.schema.json` | Exported schema, the contract for the model's structured output |
| `backend/tests/NextGenMinds.UnitTests/Quests/` | Rule tests, end-to-end cases, drift test, fixtures |

### Domain and safety rules enforced

- **Rule 2 (four pillars + Show):** `PillarCoverageRule`; tested per missing pillar, no Show, two Shows, Show not last.
- **Rule 4 (validation before a child sees a Quest):** the whole validator is the deterministic step; S0.3 adds the safety review and M2 the adult approval.
- **Rule 3 (AI never makes the child's work):** not touched here; that belongs to the generator prompt in S0.3.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Strict System.Text.Json parsing of the same records the schema comes from | A JSON Schema validator package (e.g. JsonSchema.Net) | No new dependency; records and schema can't drift (a test guards the file) | Only the first JSON error is reported per try. Revisit if retries show models fixing one schema error at a time |
| Schema exported with the built-in `JsonSchemaExporter` | Hand-written schema | Single source of truth | Limits like "≤ 25 words" aren't in the schema; the rules enforce them |
| Word lists + regex for blocked activities | An AI check | Deterministic, testable, free, fast | Misses unlisted words and deliberate evasion; the S0.3 safety review is the backstop. Some false positives ("heated" in harmless use) |
| `safetyNotes` not scanned for blocked terms | Scan everything | "Keep the juice away from the stove" is a good note and must not fail the Quest | A note that *tells* someone to do a blocked thing isn't caught here; S0.3's safety review must read `safetyNotes` and `adultSteps` |
| Knife allowed if any adult step mentions cutting (Quest-wide) | Per-mission or per-step check | Matches the plan's wording; simple | Weak: an adult step "Cut the box open" covers a child's knife step. Tighten in a follow-up |
| Function-word ratio for the language check | A language-detection package or an AI call | No dependency, deterministic | Rough for short texts; thresholds are guesses until S0.3/S0.4 show real output |
| `Result<TValue, TError>` with a typed error list | `Result<T>` with one shared `Error` type | Keeps code, message and path typed | Proposed as D-017 for Ntsika to accept |
| Rule data in embedded `*.v1.json` files | Data in appsettings | Long lists stay out of config; versioned with the code | Changing a list needs a deploy |

## Known limitations and follow-ups

- **isiXhosa:** the function-word list and the `juice-lab-xh.json` fixture were written by a non-speaker. A speaker should check them before the S0.4 evals.
- **Knife rule** is Quest-wide (see trade-offs). Suggested follow-up: a knife in a child step must name an adult in that same step.
- **Evasion** such as "st0ve" or look-alike letters isn't handled. Fine for model output; revisit when child-typed interests feed the prompt.
- **Data to tune with Ntsika:** the allowlist, blocked terms and food words are v1 guesses. Food detection is coarse ("strawberries" alone isn't seen as food).
- **For S0.3:** the safety-review prompt must explicitly review `safetyNotes` and `adultSteps`; the retry prompt should quote the error codes and paths.
- **Redundant errors:** a material like "soldering iron" yields both `materials.notAllowed` and `activity.blocked`. Correct, just noisy.
- **Start-up check:** rule data loads on first use, so a missing data file shows on the first validation (covered by a DI test), not at app start.

## How to try it

```
dotnet test backend --filter "FullyQualifiedName~Quests"      # all Quest tests (no Docker needed)
```

To see a failure list, take `backend/tests/NextGenMinds.UnitTests/Quests/Fixtures/juice-lab.json`, change a step to
"Heat the juice on the stove." and remove the Engineer mission; `QuestValidatorEndToEndTests` shows how to call
`IQuestValidator.Validate(json)` through DI. To regenerate the schema after changing the records:

```
UPDATE_QUEST_SCHEMA=1 dotnet test backend/tests/NextGenMinds.UnitTests --filter Generate_Always_MatchesCommittedSchemaFile
```
