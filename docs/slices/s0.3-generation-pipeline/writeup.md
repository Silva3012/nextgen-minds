# S0.3 — Generation pipeline

| | |
| --- | --- |
| Milestone | M0 |
| Branch / PR | `feature/s0.3-generation-pipeline` / see RUN_STATE |
| User story | As Ntsika, I can run one console command with a Quest request and get back a Quest that passed the S0.2 validator and an AI safety review, with every AI call's tokens, cost and latency logged. |
| Relevant decisions | [D-004](../../decisions/D-004-background-generation.md), [D-005](../../decisions/D-005-ai-output-handling.md), [D-010](../../decisions/D-010-llm-provider.md) (Anthropic API, Claude Haiku 5.5; accepted in PR #12), [D-017](../../decisions/D-017-shared-result-shape.md) (Proposed) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S0.2 |

## What was built

- **User-visible (for Ntsika):** `backend/tools/NextGenMinds.GenerateQuest`, a console tool that makes one Quest and prints it with a table of AI calls.
- **Backend:**
  - `Shared/Ai`: the provider-neutral seams `IQuestGenerator`, `ISafetyReviewer`, `IAiCallLogger`, plus `AiCallRecord`, prompt loading (`PromptTemplate`, `PromptLoader`) and `AnthropicOptions` (`Ai:Anthropic`).
  - `Shared/Ai/Anthropic`: `AnthropicStructuredCaller` (the only place that calls the API), `AnthropicQuestGenerator`, `AnthropicSafetyReviewer`, `QuestOutputSchema`. Uses the official `Anthropic` 13.18.0 NuGet package (approved by Ntsika).
  - `Modules/Quests/Generation`: `QuestRequest`, `IQuestGenerationPipeline` / `QuestGenerationPipeline`, `QuestGenerationFailure` and its codes.
  - `backend/prompts/quest-generator/v1.md` and `backend/prompts/safety-review/v1.md`, copied to the build output and the Docker image.
- **Tests:** 42 new tests. Pipeline paths with fakes; prompt rendering; schema shaping; options; provider failures (500, 401, refused connection, timeout) through the real SDK against a local fake server; log privacy; the API booting with no key (integration). Totals: 223 unit and 6 integration tests pass.

## Why

M0 has to prove the AI can write Quests that pass our rules before any accounts or screens exist (plan: S0.3, then S0.4 evals).
Domain rule 4 says no generated Quest reaches a child without schema validation, rule checks, safety review and adult approval.
This slice builds the first three steps. Rule 8 says every AI call is logged. D-010 chose the Anthropic API with Haiku 5.5 because it cost about R0.06 a Quest in the spike.

## How it works

### Data flow

```mermaid
sequenceDiagram
  participant T as GenerateQuest tool (later: S2.1 worker)
  participant P as QuestGenerationPipeline
  participant G as AnthropicQuestGenerator
  participant V as QuestValidator (S0.2)
  participant S as AnthropicSafetyReviewer
  participant L as IAiCallLogger
  T->>P: GenerateAsync(QuestRequest)
  loop up to 3 attempts
    P->>G: draft (request + earlier rejection reasons)
    G-->>P: JSON or failure (call record)
    P->>L: log the call
    P->>V: Validate(json)
  end
  P->>S: review valid Quest
  S-->>P: { safe, concerns[] }
  P->>L: log the call
  P-->>T: Result<Quest, QuestGenerationFailure>
```

1. `QuestRequest` holds interests, sessions, minutes per session and age band. It holds nothing that identifies a child.
2. The generator renders `quest-generator/v1.md`, filling the allowlist, blocked terms and limits from the validator's own data, so the prompt and the checks can't drift apart. It asks for structured JSON output against `quest.v1.schema.json`, with the language fixed to `"en"`.
3. The validator checks the answer. If it fails, the pipeline sends the rejected JSON back as an assistant turn, followed by a user turn listing every `[code] path: message`. It tries at most 3 times in total.
4. A valid Quest goes to a second, narrow call (`safety-review/v1.md`) that returns `{ safe, concerns[] }`. The review fails closed: `safe:false`, any concern, or an unreadable or failed review means no Quest.
5. Every call produces an `AiCallRecord` and goes to `IAiCallLogger`, whatever happens. The record holds purpose, prompt version, model, input and output tokens, cost in USD (from the configured prices), latency and outcome. The v1 logger writes structured `ILogger` entries with no prompt text, Quest text or key.
6. Failures come back as a `Result` with one of three stable codes:
   - `generation.invalidAfterRetries`: drafts came back but none passed the rules.
   - `generation.providerFailed`: no usable draft, or the safety call failed. This also covers timeouts, HTTP errors and a missing key.
   - `generation.unsafe`: the review raised concerns.

### Key files

| File | Role |
| --- | --- |
| `backend/src/NextGenMinds.Api/Modules/Quests/Generation/QuestGenerationPipeline.cs` | The loop: generate → validate → retry → review → log |
| `backend/src/NextGenMinds.Api/Shared/Ai/Anthropic/AnthropicStructuredCaller.cs` | The one SDK call: structured output, effort, timeout, stop-reason and exception mapping |
| `backend/src/NextGenMinds.Api/Shared/Ai/Anthropic/QuestOutputSchema.cs` | Turns the committed schema into the output format |
| `backend/prompts/quest-generator/v1.md`, `backend/prompts/safety-review/v1.md` | Versioned prompts |
| `backend/src/NextGenMinds.Api/appsettings.json` (`Ai:Anthropic`) | Model, effort, max tokens, timeout, prices |
| `backend/tools/NextGenMinds.GenerateQuest/` | Console tool and its README |

### Domain and safety rules enforced

- **Rule 3 (the AI never makes the child's work):** enforced by the generator prompt rule and checked by the safety-review prompt.
- **Rule 4:** the pipeline returns a Quest only after the validator and a safe review. Tested for unsafe, for concerns with `safe:true`, and for a failed review. Adult approval comes later (S2.3).
- **Rule 6:** `QuestRequest` has exactly four non-identifying fields, pinned by a test. The logs carry no free text, also tested.
- **Rule 7:** each call has one narrow purpose and a versioned prompt. There is no chat.
- **Rule 8:** every attempt is logged, including failures and timeouts. Tested.
- **Secrets:** the key comes only from user-secrets or the environment. A 401 test shows the key is not echoed.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Official `Anthropic` SDK | Plain `HttpClient`, as in the spike | Typed requests, built-in retries and typed errors; less code we own (Ntsika's call) | One more package to keep current |
| One time limit per attempt (`TimeoutSeconds`, 600 s) that also covers the SDK's own retries | No limit, or a limit per HTTP request | Puts a ceiling on a run (about 40 min at worst) and keeps the call from hanging, which is what crashed the spike | Tune after real runs. Background work (D-004) can tolerate it |
| `ILogger`-backed call log | `AiCallLog` table now | No EF migrations exist yet (they start in S1.1). The interface is ready for a DB-backed logger | Add the table with the Insights module |
| Missing key returns `notConfigured` instead of failing at startup | Require the key at startup | CI and the integration tests boot the API with no key | — |
| The SDK keeps its own long-lived HttpClient | A named client from `IHttpClientFactory` (the SDK exposes a settable `HttpClient`) | Our code creates no HttpClient, and the singleton client meets the rule's intent | Switch before S2.1 runs this inside the API host |

## Known limitations and follow-ups

- **Not yet run against the live API.** The cloud session has no key. The first real run (below) is the only check of the request shape, the effort setting and the retry turns.
- **No request-echo check (Reviewer).** The validator compares minutes to the Quest's own `minutesPerSession`. A model that changes sessions, minutes or interests would still pass. Suggested for S0.4 (also scored by the eval) or S2.1 at the latest.
- With no key, the pipeline still makes 3 attempts. Each one is logged as `notConfigured`. Suggested: stop early on outcomes that can't recover (`notConfigured`, 4xx other than 408 and 429).
- The schema file is re-read on every generator call (suggested: cache it). A non-Anthropic exception from the SDK, such as a malformed 200 body, is untested (suggested: test it and map it to `unreadable`).
- A full `docker build` couldn't run in the sandbox (NuGet TLS). `dotnet publish` output was checked instead. CI's image build is the real check.
- English only. isiXhosa is out of scope for now (Ntsika, 2026-12-09).

## How to try it

In PowerShell, from the repo root (this makes one billed call pair, about US$0.003 on Haiku 5.5):

```powershell
dotnet user-secrets set "Ai:Anthropic:ApiKey" "<your key>" --project backend/tools/NextGenMinds.GenerateQuest
dotnet run --project backend/tools/NextGenMinds.GenerateQuest -- --interests "football,music" --sessions 6 --minutes 45
```

Expect the Quest as JSON and a call table with a `quest-generation` row (one per attempt) and a `safety-review` row, all `succeeded`, with nonzero tokens and cost. Exit code 0.
