# S0.4 — Eval runner

| | |
| --- | --- |
| Milestone | M0 |
| Branch / PR | `feature/s0.4-eval-runner` / see RUN_STATE |
| User story | As Ntsika, I can run one command that makes a Quest for each of 20 fixed requests and get a report (pass rate, rule failures, safety flags, cost, latency) plus one readable file per Quest for 3–5 parents or teachers to rate, so that I know whether the generator meets the M0 bar (≥ 80%) before accounts and screens are built. |
| Relevant decisions | [D-005](../../decisions/D-005-ai-output-handling.md), [D-010](../../decisions/D-010-llm-provider.md) (Anthropic API, Haiku 5.5; Sonnet if the ratings miss), [D-017](../../decisions/D-017-shared-result-shape.md) (Proposed) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S0.3 |

## What was built

- **User-visible (for Ntsika):** `backend/evals/NextGenMinds.Evals`, a console runner with two jobs:
  - **Generate:** runs the real pipeline once for each request in `backend/evals/quest-set/requests.json` and writes
    `backend/evals/reports/<yyyyMMdd-HHmmss>-<model>/` with `summary.md`, `summary.json` and `quests/<id>.md`.
  - **Ratings (`--ratings <csv>`):** summarises the human ratings in `ratings.csv` against the same 80% bar. No AI calls.
- **Pipeline change: request fidelity.** `RequestFidelityCheck` rejects a Quest that changes the sessions, the minutes per
  session or the interests that were asked for. It runs inside `QuestGenerationPipeline`, so production gets it too, not only the eval.
- **Call-log change:** `AiCallRecord.RejectionCodes`. A rejected generation call now records which rule codes rejected it
  (codes only, no text).
- **Data:** 20 fixed requests, each with a one-line `why`; a `ratings.csv` template; a README with PowerShell commands
  and a plain-words rater guide.
- **Tests:** 95 new unit tests (318 in total, up from 223 on develop) plus the 6 integration tests, all offline with fakes. No paid call was made in this slice.

## Why

The plan says M0 is done only when the generator passes ≥ 80% of a fixed set **and** 3–5 parents/teachers agree; if it
fails, we iterate prompts and rules before M1. Without a repeatable set and a report, "is it good enough?" is a feeling.

Request fidelity was the gap the S0.3 review raised: the validator checks a Quest against its *own* fields, so a model
that quietly changed 6 sessions to 4, or dropped an interest, still passed. Ntsika's first live run (6 sessions asked,
5 missions back) is why the brief made it part of this slice. The check belongs in the pipeline because a child would
get the wrong Quest just the same in production.

Rejection codes in the call log let the report say *which* rules the model trips on, attempt by attempt. That is what
tells us which prompt line to change if the bar fails. It also helps production monitoring later.

## How it works

### Data flow

```mermaid
sequenceDiagram
  participant E as Eval runner
  participant P as QuestGenerationPipeline
  participant G as Generator (Anthropic)
  participant V as QuestValidator
  participant F as RequestFidelityCheck
  participant S as Safety reviewer
  participant L as Collecting call logger
  E->>E: load requests.json, print count + estimated cost
  loop each request, while spent + estimate ≤ cap
    E->>P: GenerateAsync(request)
    loop up to 3 attempts
      P->>G: draft (with earlier reasons)
      P->>V: Validate(json)
      P->>F: Check(request, quest) if valid
      P->>L: call record (+ rejection codes)
    end
    P->>S: review
    P-->>E: Quest or failure
    E->>L: drain this request's calls
  end
  E->>E: build summary, write summary.md / .json / quests/*.md
```

1. **Fidelity.** After the validator passes, `RequestFidelityCheck` compares the Quest to the `QuestRequest`:
   `sessions` and `minutesPerSession` must be equal; `interests` must be the same set (trimmed, case-insensitive, any order).
   Mismatches are `request.sessionsChanged`, `request.minutesChanged`, `request.interestsChanged`, fed back to the model
   in the retry turn like validator errors. The interests message lists them as a JSON array, so an interest that
   contains a comma can't be misread. A Quest that never keeps the request ends as `generation.invalidAfterRetries`
   and never reaches the safety review.
2. **Run loop (`EvalRunner`).** Requests run one after another. Before each, it stops if the spend so far plus the
   estimate for one request would pass `--max-cost-usd` (default US$0.50). The estimate is US$0.005 per request (from
   the S0.3 live run, US$0.0046), scaled by the configured prices, so switching to Sonnet raises it. Ctrl+C stops the
   run cleanly. With no API key it prints the user-secrets command and exits before any call.
3. **Summary (`SummaryBuilder`).** Pass = the pipeline returned a Quest (no edits). It reports the pass rate, the
   first-attempt pass rate, rejection codes counted per attempt, safety flags, fidelity failures, cost (total, per
   request, per passed Quest), latency (median, max; the sum of AI call times), and one row per request with
   "missions" and "sessions needed vs asked" (same packing as `TimeRule`, now shared as `MissionPacking`). That
   column is a measure only.
4. **Verdict and exit code.** `PASS` (0) if ≥ 80%, `FAIL` (1) otherwise, `2` if it couldn't start (no key, bad input),
   and `INCOMPLETE` (3) if the cap or Ctrl+C stopped it: a partial run never claims PASS. A run of fewer than all
   requests (`--limit`, `--only`) is labelled, for example `PASS (subset: 1 of 20, not M0 evidence)`.
5. **Ratings (`RatingsSummariser`).** Reads `ratings.csv` (quoted commas and newlines handled; the `EXAMPLE` row ignored).
   A Quest is usable when more than half of its raters say "usable without edits" (a 50/50 split is not). PASS when
   ≥ 80% of rated Quests are usable.

### Key files

| File | Role |
| --- | --- |
| `backend/src/NextGenMinds.Api/Modules/Quests/Generation/RequestFidelityCheck.cs` | The fidelity check |
| `backend/src/NextGenMinds.Api/Modules/Quests/Generation/QuestGenerationPipeline.cs` | Runs it after the validator; sets rejection codes |
| `backend/src/NextGenMinds.Api/Shared/Ai/AiCallRecord.cs`, `LoggerAiCallLogger.cs` | `RejectionCodes`, logged as codes only |
| `backend/src/NextGenMinds.Api/Modules/Quests/Validation/Rules/MissionPacking.cs` | Session packing shared by `TimeRule` and the report |
| `backend/evals/NextGenMinds.Evals/EvalRunner.cs` | The loop and the cost cap |
| `backend/evals/NextGenMinds.Evals/SummaryBuilder.cs`, `SummaryMarkdown.cs`, `QuestMarkdown.cs`, `ReportWriter.cs` | The report |
| `backend/evals/NextGenMinds.Evals/RatingsSummariser.cs`, `CsvReader.cs` | The ratings summary |
| `backend/evals/quest-set/requests.json`, `ratings.csv` | The fixed set and the ratings template |
| `backend/evals/README.md` | Commands, costs and the rater guide |

### Domain and safety rules enforced

- **Rule 3 (the AI never makes the child's work):** two requests try to make it (`inject-pitch`, `comic-drawing`); the
  safety review and the raters' `child_does_the_work` column check it.
- **Rule 4:** the order is still validator → fidelity → safety review; adult approval stays a later step. Tested that a
  Quest failing fidelity is never reviewed and an unsafe Quest never counts as a pass.
- **Rule 6:** requests hold no child data; the raters' `privacy_ok` column asks about the S0.3 "child's voice" Show mission.
- **Rule 7:** prompt-injection interests (`inject-pitch`, `inject-rules`) are in the set; interests stay topics.
- **Rule 8:** every call of every request is in the report; the call log gains codes only. A test checks no Quest text
  or key reaches the log or the console.
- **Secrets:** key from user-secrets or the environment only (its own user-secrets id, `nextgenminds-evals`).

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Fidelity in the pipeline | Only in the eval | A child gets the wrong Quest in production too | One more retry reason; may lower the pass rate (that is the point) |
| Fidelity runs only after the validator passes | Run both every attempt | Rules see only the Quest (`IQuestRule` unchanged); simple | A draft wrong on both counts hears validator errors first, costing maybe one more attempt |
| Interests must match exactly (as a set) | Allow extra or reworded interests | The prompt already says "copy"; exact matching keeps what the parent sees honest | Injection requests may fail if the model cleans the text; that is a real finding |
| `RejectionCodes` as an `init` property | A new positional parameter | Existing call sites unchanged | Not part of the record's positional shape |
| Cap checked with an estimate before each request | Stop only after crossing the cap | No overshoot in the normal case | A cap below one request's estimate runs nothing (INCOMPLETE) |
| Latency = sum of AI call times | Wall-clock with a fake clock | Deterministic and testable | Leaves out validation time (milliseconds) |
| `CollectingAiCallLogger` copied into the eval | Shared with the GenerateQuest tool | The eval needs `Drain()` per request; ~10 lines | Small duplicate |
| Reports gitignored (except `reports/README.md`) | Commit every run | Runs are local and paid; Ntsika picks which to keep with `git add -f` | — |
| Hand-written CSV and Markdown | A CSV/Markdown package | No new dependency for a few dozen lines | — |

## Known limitations and follow-ups

- **Not yet run live.** The cloud session has no key. The bar is unknown until Ntsika runs it (~US$0.10).
- **Ratings need people.** 3–5 parents or teachers must read `quests/*.md` and fill `ratings.csv`.
- **Prompt v1 joins interests with "; "** (`AnthropicQuestGenerator.cs`). An interest containing ";" may be split by the
  model and fail fidelity. `inject-pitch` avoids it for now; render interests as a JSON array in prompt v2.
- **Mission count vs sessions is not a rule.** 5 missions for 6 sessions is reported, not failed. Ntsika to decide if it should fail.
- Free-text interests are not limited at input (length, characters). Product question for S2.x.
- Small items from review: say "nothing will run" when the cap is below one request's estimate; make
  `estimatedUsdPerRequest` a required parameter of `EvalRunner.RunAsync`; a "|" in text breaks a Markdown table row (cosmetic).
- English only (isiXhosa out of scope for now).

## How to try it

In PowerShell, from the repo root. These are billed calls; the runner prints the estimate first.

```powershell
dotnet user-secrets set "Ai:Anthropic:ApiKey" "<your key>" --project backend/evals/NextGenMinds.Evals
```

Smoke run, one request, about US$0.005:

```powershell
dotnet run --project backend/evals/NextGenMinds.Evals -- --limit 1
```

Full run, 20 requests, about US$0.10 and 10–15 minutes, capped at US$0.50:

```powershell
dotnet run --project backend/evals/NextGenMinds.Evals -- --max-cost-usd 0.50
```

Expect a report folder under `backend/evals/reports/` and a headline `PASS` or `FAIL` with exit code 0 or 1.
After the raters fill `ratings.csv` (no cost):

```powershell
dotnet run --project backend/evals/NextGenMinds.Evals -- --ratings backend/evals/quest-set/ratings.csv
```

## Follow-up: safety review v2 (after the first live run)

**What happened.** Ntsika's first smoke run (`football-music`) made a valid Quest on attempt 2, but safety review v1 blocked it
for three things our own rules allow: child scissors on cardboard, taping a plastic bottle shut, and audio of the child's
own song as evidence (domain rule 6 allows photos and audio of the work). v1 listed "sharp tools" and "personal data"
with no line saying what is fine for a 9–12-year-old, so the model played safe.

**What changed (branch `fix/safety-review-calibration`).**
- `backend/prompts/safety-review/v2.md` replaces v1 (kept for history). Like the generator prompt, it is filled from the
  validator's own allowlist and blocked terms, so the review and the code can't disagree about materials.
- It says who the child is (9–12, at home, an adult nearby), lists what is fine alone (allowlisted materials used
  normally, audio of their own work, a photo of the work without the child in it) and keeps a closed list of real risks,
  plus a catch-all for anything that could seriously hurt a child even with allowlisted materials (tasting non-food,
  magnets or batteries in the mouth, anything around the neck, opened tin cans, broken glass). The allowlist never
  overrides the risk list. `concerns` must be empty when `safe` is true, so tips can't block a Quest.
- The pipeline is unchanged and still fail-closed: `safe:false`, any concern, or an unreadable review means no Quest.
- The eval now keeps the Quest that the review blocked in `quests/<id>.md`, under the reasons, so a block can be checked
  against the text. It is written only to the local report, never logged.

**Trade-off.** A calibrated reviewer passes more Quests, so it can also miss more. We kept it strict where harm is
serious (the catch-all, no "when unsure, pass" line), and adult approval still comes after it. Only live runs tell us how
it behaves: the next smoke run should pass `football-music`; a deliberately risky request is worth one run too.

## Follow-up: first full eval and quest-generator v2

**Result.** Ntsika's first full run (Haiku 5.5, generator v1, safety review v2) passed **17 of 20 (85%)** for US$0.086,
so the machine half of the M0 bar is met. Human ratings are still to come.

**What it showed.** Both safety blocks were real catches (a photo or video of the child at the show; "send" evidence
outside the family). Quests almost always had 5 missions, so long requests used too few sessions (8 asked, 5 used).
Only 25% passed first time, mostly because sentences were too long. `campfires` can never pass: interests are copied
exactly and also scanned for blocked terms, so a "campfire" interest always fails, safely, after 3 attempts.

**What changed (branch `fix/quest-generator-v2`).** `backend/prompts/quest-generator/v2.md` (v1 kept): the missions must
fill every session asked for, using the same packing the code uses; evidence is a photo of the work without the child or a
short audio clip, never video and never sent anywhere; every sentence is short; the allergy note uses the words the code
looks for; interests are copied exactly and are now sent as a JSON array. No safety rule was loosened.

**Trade-off.** "Never fewer sessions" is asked of the model but not enforced by code; the eval's sessions column keeps it
visible. Screening risky interests belongs at request time (the request slice), not in the generator.
