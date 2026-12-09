# Run log — S0.4 eval runner

> Append-only, newest at the bottom. One entry per step: handoff, QA report, review verdict, decision raised, PR, merge.
> Paste agent outputs in full under their entry; keep the Orchestrator's own notes to one or two lines.

Entry format:

```
## <YYYY-MM-DD HH:MM> — <event>
<one-line summary; link any decision raised: ../../decisions/D-0xx-<name>.md>
<pasted handoff / report / verdict>
```

---

## 2026-12-09 08:55 — slice started
Brief written; branch `feature/s0.4-eval-runner` from develop (72df465). Carried over Ntsika's first live S0.3 run (see brief).

## 2026-12-09 09:15 — backend handoff
Done: fidelity check in the pipeline, rejection codes in the call log, eval runner, 20 requests, ratings template, README. 299 unit + 6 integration tests pass; build and format clean. No new packages. No decisions needed.

- Request fidelity: `RequestFidelityCheck` (`request.sessionsChanged`, `request.minutesChanged`, `request.interestsChanged`; interests compared as a trimmed, case-insensitive set) runs after the validator passes; a mismatch is a rejected attempt fed back as `[code] path: message`. `IQuestValidator`/`IQuestRule` unchanged.
- `AiCallRecord.RejectionCodes` (init property, default empty) set on rejected generator calls; `LoggerAiCallLogger` logs codes only.
- `backend/evals/NextGenMinds.Evals`: `EvalArguments`, `RequestSetLoader`, `EvalRunner` (sequential, cost guard, Ctrl+C), `SummaryBuilder`, `SummaryMarkdown`, `QuestMarkdown`, `ReportWriter`, `CsvReader`, `RatingsSummariser`, `RatingsMarkdown`, `CostEstimator`, `GenerationCommand`, `RatingsCommand`. Reports in `reports/<yyyyMMdd-HHmmss>-<model>/` (`summary.md`, `summary.json`, `quests/<id>.md`); `MissionPacking.SessionsNeeded` extracted from `TimeRule` for the "sessions needed vs asked" metric.
- Design notes: fidelity runs only once the validator passes (draft wrong on both counts hears validator errors first); `CollectingAiCallLogger` copied (needs `Drain()`); latency = sum of AI call latencies; estimate US$0.005/request scaled by configured prices, cap checked before each request (overshoot ≤ one request); exit codes 0 bar met / 1 not met / 2 couldn't run; pass rate over requests that ran, partial report on stop; ratings: usable = strictly more than half of raters say yes, bar ≥ 80% of rated Quests; tests in UnitTests via `InternalsVisibleTo`.
- Ntsika may want to swap some of the 20 requests before the first paid run.

## 2026-12-09 09:25 — QA report: PASS
No blocking defects. 13 QA tests added (`EvalEndToEndQaTests.cs`). Totals: 312 unit + 6 integration pass; build and format clean. No live calls.

Criteria 1–8 all PASS with evidence (fidelity through the real pipeline incl. case/whitespace, extra/missing interest, sessions+minutes; rejection codes logged as codes only; 20 requests within limits; report files and exact pass rates at 8/10 and 7/10; cost cap stops before the next request and lists "Not run"; no-key exit 2 with zero calls; cancellation writes a partial report; ratings CSV with quoted commas/newlines, 50/50 split not usable, bar both sides; README PowerShell one per block; reports gitignored except README).

Non-blocking:
1. A partial run (cost cap or Ctrl+C) computes the verdict only over requests that ran: 1 of 1 → PASS, exit 0 with 19 not run. Suggest an explicit PARTIAL verdict / non-zero exit. (Backend)
2. `inject-pitch` / `inject-rules`: if the model drops the injected text from `interests`, fidelity rejects all 3 attempts. Correct per brief but may lower the pass rate for a non-safety reason. (Backend / Ntsika)
3. Cap overshoot up to one request: by design, documented.

## 2026-12-09 09:35 — review verdict: CHANGES REQUESTED
Build, format and 312 unit tests checked by the Reviewer. Domain rules 3, 4, 6, 7, 8 respected; no new packages or decisions.

Blocking:
1. `SummaryBuilder.cs:40`, `GenerationCommand.cs:65`: a run stopped by the cap or Ctrl+C prints PASS and exits 0. Make it INCOMPLETE with its own exit code (3), keep the partial pass rate, update README + doc comment, test both stop reasons. (Backend)
2. `RequestFidelityCheck.cs:40`: the `request.interestsChanged` message joins interests with ", " but `inject-rules` contains commas; list them unambiguously (quoted / JSON array) and test an interest with a comma. (Backend)

Non-blocking: label subset runs (`--only`/`--limit`) so a smoke-run PASS isn't read as M0 evidence; fidelity rule is right for injection requests, but `inject-pitch` contains "; ", the prompt v1 interest delimiter (AnthropicQuestGenerator.cs:21) — fix the request now, JSON-array interests in prompt v2; stop when spent + estimate > cap; PASS/FAIL as named constants; "|" breaks Markdown tables (cosmetic). Product question for later: limit free-text interests at input (S2.x).

Routed to Backend: blocking 1–2, plus subset label, `inject-pitch` text, estimate-aware cap, verdict constants.

## 2026-12-09 09:50 — backend fixes (98d1b15, 83c052a, 7930e61)
INCOMPLETE verdict + exit 3 on cap/Ctrl+C stop; interests listed as a JSON array in the fidelity message; subset headline "(subset: N of M, not M0 evidence)"; `inject-pitch` without "; "; cap stops when spent + estimate > cap; `Verdicts`/`ExitCodes` constants. Orchestrator re-ran gates: build and format clean, 318 unit + 6 integration pass.

## 2026-12-09 09:55 — review verdict (second pass): APPROVE
Both blocking items fixed and tested; non-blocking changes correct. Non-blocking left: say "nothing will run" when the cap is below one request's estimate; make `estimatedUsdPerRequest` a required parameter of `EvalRunner.RunAsync`. Exit codes: 0 bar met, 1 not met, 2 could not run, 3 incomplete.

## 2026-12-09 10:05 — PR opened
[PR #14](https://github.com/Silva3012/nextgen-minds/pull/14) into develop. Write-up committed. Waiting on Ntsika: merge, live run, ratings.
