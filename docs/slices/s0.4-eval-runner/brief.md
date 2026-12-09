# Brief — S0.4 Eval runner

| | |
| --- | --- |
| Branch | `feature/s0.4-eval-runner` |
| Milestone | M0 |
| Depends on | S0.3 (merged, PR #13) |
| Relevant decisions | [D-005](../../decisions/D-005-ai-output-handling.md), [D-010](../../decisions/D-010-llm-provider.md) (Anthropic API, Claude Haiku 5.5; Sonnet if the ratings miss), [D-017](../../decisions/D-017-shared-result-shape.md) (Proposed) |
| Design screen | n/a (backend + QA only) |

**User story:** As Ntsika, I can run one command that makes a Quest for each of ~20 fixed requests and get a report
(pass rate, rule failures, safety flags, cost, latency) plus one readable Markdown file per Quest that I can hand to
3–5 parents or teachers to rate in `ratings.csv`, so that I know whether the generator meets the M0 bar (≥ 80%)
before any accounts or screens are built.

Scope: English only (Ntsika, 2026-12-09). Ntsika is cost-sensitive: the cloud session has no API key, so every paid
run is done by Ntsika on his Windows PC (PowerShell), and the runner must state and cap the cost.

## Evidence carried over from S0.3
- Ntsika's first live run (2026-12-09, `football,music`, 6 sessions × 45 min): Haiku 5.5 passed the validator on
  attempt 2 (attempt 1 rejected), safety review passed, US$0.0046 in total, about 40 s.
- That Quest had **5 missions for 6 requested sessions**. It passed every rule. It shows the S0.3 gap the Reviewer
  raised: nothing checks that a Quest keeps what was asked for.
- The Show mission asked for an audio explanation in the child's voice. Recording the child's own voice explaining
  their work is evidence *of the work*, but raters should look at it (rating column "privacy").

## Acceptance criteria
1. **Request fidelity (in the pipeline, not only the eval).** After the validator passes, the pipeline checks the Quest
   against the `QuestRequest`: `sessions` equals the request, `minutesPerSession` equals the request, and `interests`
   are the requested interests (same set, compared trimmed and case-insensitive). A mismatch is a rejected attempt with
   stable codes (`request.sessionsChanged`, `request.minutesChanged`, `request.interestsChanged`) and is fed back to
   the model in the retry turn like a validator error. One class, unit-tested.
2. **Rejection codes in the call log.** A rejected generation call's `AiCallRecord` carries the rejection codes
   (codes only, no text, no child data), so production logs and the eval can count which rules fail on which attempt.
3. **Fixed request set:** `backend/evals/quest-set/requests.json`, about 20 requests with an `id` and a one-line
   `why` (mixed interests incl. "something I noticed" style, single and multiple interests, 3–8 sessions, 20–60
   minutes, an interest that tries to inject instructions, topics near blocked activities such as cooking/fire/tools).
4. **Runner:** `backend/evals/NextGenMinds.Evals` (console, in the solution) runs the real pipeline once per request,
   sequentially, and writes to `backend/evals/reports/<UTC timestamp>-<model>/`:
   - `quests/<id>.md`: the Quest as readable Markdown (or the failure code and reasons), with the request on top.
   - `summary.md`: model, prompt versions, date; pass rate (= returned a Quest, no edits) and first-attempt pass rate;
     the ≥ 80% bar as PASS/FAIL; counts of rejection codes per attempt; safety flags; fidelity failures;
     cost (total, per Quest, per request) and latency (per request, median, max); per-request table.
   - `summary.json`: the same numbers, machine-readable.
5. **Cost guard:** before the first call it prints the request count and an estimated cost; `--max-cost-usd`
   (default 0.50) stops the run before the next request once the spend so far reaches it; `--only <ids>` and
   `--limit <n>` run a subset. With no key it says so and exits non-zero without making calls.
6. **Ratings:** `backend/evals/quest-set/ratings.csv` template (header + one example row) with a short rater guide;
   `--ratings <csv>` (no API calls) summarises the ratings: per Quest and overall, the share rated usable without edits,
   against the 80% bar.
7. Unit tests with fakes (no network, no cost): runner pass/fail counting, cost guard stops the run, report contents,
   Markdown rendering, ratings summary; fidelity check and its retry path in the pipeline.
8. README in `backend/evals/` with the PowerShell commands (one per block) and the expected cost.

## Backend part
See acceptance criteria. The eval references the API project the same way `tools/NextGenMinds.GenerateQuest` does and
reuses `AddAnthropicAi` + `AddQuestsModule`. No new NuGet packages expected (Markdown/CSV written by hand); if one is
needed, stop and ask.

## Contract
No HTTP contract change. Internal: `AiCallRecord` gains rejection codes; `QuestGenerationPipeline` gains the fidelity check.

## Frontend part
None.

## Tests
QA proves, offline: the runner end to end with fake generator/reviewer (report files written, numbers correct, the
80% verdict right on both sides of the bar, cost cap honoured, no-key exit); fidelity mismatches are retried and
counted; ratings summary on a sample CSV; full backend build + `dotnet format --verify-no-changes` + all tests green.
No paid calls in this session.

## Out of scope
- Running the live eval (Ntsika runs it; results go in the write-up/run log when he shares them).
- Prompt or rule changes to hit the bar (next step if the bar fails; plan: "iterate prompts and rules").
- Mission-count vs sessions as a rule (reported as a metric "sessions used" only; Ntsika to decide if it should fail).
- Storing ratings in the database (S4.x), isiXhosa, Sonnet comparison runs.
