# S2.1 — Child asks for a Quest

| | |
| --- | --- |
| Milestone | M2 — Generate and approve Quests |
| Branch / PR | `feature/s2.1-request-quest` / [#23](https://github.com/Silva3012/nextgen-minds/pull/23) |
| User story | As a child, I pick what I'm into, press "Generate my project", and see my project being made and then ready, so that I get a project that fits me. |
| Relevant decisions | [D-010](../../decisions/D-010-llm-provider.md), [D-017](../../decisions/D-017-shared-result-shape.md), [D-019](../../decisions/D-019-staging-migrations.md), [D-022](../../decisions/D-022-field-error-codes.md), [D-023](../../decisions/D-023-quest-storage.md), [D-024](../../decisions/D-024-ai-cost-limits.md), [D-025](../../decisions/D-025-quest-library-sharing.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | M1, S0.3 (generation pipeline) |

## What was built

- **User-visible:**
  - A logged-in child opens **New project** (`/projects/new`, design screen 4).
  - They pick up to 3 of 8 interests, and can also type "something you noticed".
  - They can change the number of sessions and the minutes per session.
  - They press **Generate my project**.
  - A "Making your project…" page (`/projects/new/{requestId}`) shows progress until the project is ready, or shows a kind "try again" message if it failed.
  - Blocked words, the daily limit and the monthly spending cap each get a short, kind message.
- **Backend:**
  - Quests module:
    - `quests.QuestRequests` (`QuestRequestRecord`) and `quests.Quests` (`StoredQuest`: whole Quest as `jsonb` plus `SchemaVersion`, status `Draft`, D-023).
    - `POST /quest-requests` and `GET /quest-requests/{id}`, both requiring a child session.
    - A background worker (`QuestGenerationWorker`) that runs the M0 pipeline.
    - Daily and monthly limits (D-024).
    - Noticed-text screening.
  - New **Insights** module:
    - `insights.AiCallLogs` stores every AI call (rule 8).
    - `IAiSpendReader` gives the monthly total.
  - `Ai:Provider` switch (`Anthropic` | `Fake`). Fake is Development only.
  - One migration, `AddQuestRequestsAndAiCallLogs`.
- **Frontend:**
  - `features/quests/` with:
    - interest and time pickers;
    - the form;
    - status polling (`useQuestRequestStatus`);
    - mappings from status and error codes to child copy.
  - Route group `app/(child-app)/` that sends a visitor without a child session to `/login/child`.
  - "New project" in the child nav and on the child home.
  - One new colour token, `--color-selected`, for a picked chip (from screen 4).
- **Infra:** the API container app reads the Anthropic key from Key Vault secret `anthropic-api-key`. Staging is pinned to `Ai__Provider=Anthropic` and `QuestLimits__MonthlyCostCapUsd=5`.
- **Tests:**
  - 39 new unit tests:
    - limit windows (UTC day and month, including December rollover);
    - noticed-text screen;
    - request validator;
    - the Fake provider passing the real validator;
    - the Fake provider refused outside Development.
  - 30 new integration tests:
    - status flow to Ready with a stored Draft Quest;
    - Failed with no worker retry;
    - a crashing job leaving the worker alive;
    - blocked text writes nothing;
    - daily limit and monthly cap;
    - cross-child and cross-family 404;
    - adult 401;
    - `AiCallLogs` hold no child data;
    - requeue on start.
  - Vitest: three new files, 78 tests in total.
  - Playwright:
    - the M1 smoke flow now also requests a project;
    - a new spec covers the blocked word and the daily limit.
  - Totals: 462 unit, 158 integration, 78 Vitest, 2 e2e.

## Why

This is the first slice where a child's action spends money and calls an AI model, so it carries the guard rails M2 needs:
- Rule 4: no Quest reaches a child without validation, rule checks and safety review. The pipeline from S0.3 does this, and approval comes in S2.3.
- Rule 7: AI calls use only narrow, versioned prompts.
- Rule 8: every AI call is logged.
- D-024: a hard cap on spend, because staging is public and the budget is small.

Generation takes several seconds and can fail, so it runs in the background and the child's page checks on it instead of waiting on one long request.

## How it works

### Data flow

```mermaid
sequenceDiagram
    participant C as Child (browser)
    participant A as API
    participant W as Worker
    participant P as Pipeline (S0.3)
    participant D as PostgreSQL
    C->>A: POST /quest-requests {interests, noticed, sessions, minutes}
    A->>A: validate + screen noticed text
    A->>D: count today's requests; sum this month's AiCallLogs
    A->>D: insert QuestRequest (Queued)
    A->>W: enqueue id (Channel)
    A-->>C: 202 {id}
    W->>D: Queued → Generating
    W->>P: GenerateAsync (interests as words, no child data)
    P->>D: AiCallLogs row per model call
    P-->>W: Quest or failure
    W->>D: StoredQuest (Draft) + Ready, or Failed + code
    loop every 1.5 s
      C->>A: GET /quest-requests/{id}
      A-->>C: {status, questId?, failureMessage?}
    end
```

1. **Validation** (`QuestRequestValidator`):
   - interests must come from a fixed list of 8 keys, at most 3, no duplicates;
   - the noticed text is at most 100 characters;
   - sessions 3–10, minutes 15–90;
   - at least one interest or a noticed text.

   `NoticedTextScreen` checks the noticed text against the Quest blocked-activity terms, using the same `BlockedTermPattern` as `BlockedActivitiesRule`. Failures are 400s with D-022 `fieldCodes`. Nothing is saved or queued.
2. **Limits** (`QuestRequestService`):
   - The child's requests since 00:00 UTC, failed ones included. A 6th gets 429 `daily_limit_reached`.
   - Then `IAiSpendReader` sums this UTC month's `AiCallLogs`. At or over the cap gets 429 `monthly_cap_reached`.
3. **Worker:**
   - `QuestJobChannel` (a `Channel<Guid>`) feeds `QuestGenerationWorker`, which opens a DI scope per job and runs `QuestRequestProcessor`.
   - The processor reads the row without the tenant filter, because the worker has no signed-in family. Family and child come from the stored row, never from input.
   - It marks the row Generating and calls the pipeline once. The pipeline makes up to 3 attempts itself, so the worker never retries.
   - It stores a Draft Quest and marks Ready, or marks Failed with the pipeline's code.
   - An unexpected exception marks the request `generation.unexpected` and the worker carries on. This `catch (Exception)` sits at the job boundary, the background equivalent of the global exception handler.
   - On start, rows left Generating go back to Queued and every Queued row is enqueued in order.
4. **AiCallLog:**
   - `DbAiCallLogger` writes one row per model call, each in its own scope, because the pipeline is a singleton.
   - A row holds purpose, prompt version, model, tokens, cost, latency, outcome, rejection codes and time. It holds no prompt, reply, family or child.
   - The write ignores shutdown cancellation, because the call has already been paid for.
5. **Privacy:** the prompt gets the interests' display words ("Football") and the noticed text, as items of a JSON array that the prompt treats as topics, not instructions. It never gets a name or id. Tests check that the name, id and noticed text appear in no `AiCallLogs` row.

### Key files

| File | Role |
| --- | --- |
| `backend/.../Quests/Requests/QuestRequestService.cs` | Validate, check limits, save, enqueue |
| `backend/.../Quests/Requests/QuestRequestValidator.cs`, `NoticedTextScreen.cs`, `QuestRequestBounds.cs` | Input rules and blocked-word screen |
| `backend/.../Quests/Requests/QuestGenerationWorker.cs`, `QuestJobChannel.cs` | Background loop, requeue on start |
| `backend/.../Quests/Requests/QuestRequestProcessor.cs` | One job: Queued → Generating → Ready/Failed |
| `backend/.../Quests/Requests/QuestLimitWindows.cs`, `QuestLimitsOptions.cs` | UTC day/month windows, configured limits |
| `backend/.../Quests/Requests/QuestRequestEndpoints.cs` | Thin endpoints, `Result` → HTTP |
| `backend/.../Insights/DbAiCallLogger.cs`, `AiSpendReader.cs` | Rule 8 log and monthly spend |
| `backend/.../Quests/QuestsModule.cs` | Registration, `Ai:Provider` switch and its Development-only guard |
| `infra/main.bicep`, `infra/modules/apps.bicep` | Key Vault secret → `Ai__Anthropic__ApiKey`, cap setting |
| `frontend/features/quests/components/NewProjectForm.tsx` | Screen 4 |
| `frontend/features/quests/hooks/useQuestRequestStatus.ts` | Polling that stops on Ready/Failed |
| `frontend/features/quests/requestProblems.ts` | Error codes → child copy |

### Domain and safety rules enforced

- **Rule 3 (AI never makes the child's work):** unchanged. The prompt asks for a project plan only.
- **Rule 4 (validation → rules → safety → adult approval):** the worker only stores what the S0.3 pipeline passed. Stored Quests are `Draft`, and S2.3 adds approval.
- **Rule 5 (child sessions):** both endpoints use the Child policy. A request id belonging to another child is 404.
- **Rule 6 (minimal child data):** the prompt and logs have no child data. `UsedFreeText` marks requests that included the child's own words (D-025).
- **Rule 7 (narrow, versioned prompts):** only the existing `quest-generator` and `safety-review` templates are called.
- **Rule 8 (every AI call logged):** `insights.AiCallLogs`, tested.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| In-process `Channel` + `BackgroundService` | A queue service (Azure Service Bus / Storage Queue) | No new infrastructure or cost. The plan already chose it (CLAUDE.md stack). | Jobs only survive a restart through the requeue-on-start step, and the claim is safe for one instance only (D-019). Revisit before raising `maxReplicas`. |
| Worker never retries a failed pipeline run | Retry the whole pipeline | The pipeline already makes 3 attempts; another retry would triple the cost | A short provider outage fails the request; the child presses "Try again" |
| Polling every 1.5 s | Server-sent events or WebSockets | Simplest with TanStack Query and cookies; generation takes seconds | Some extra requests while waiting; revisit if many children use it at once |
| Daily count includes failed requests; check is not atomic | Count only successes; lock per child | Stops repeated retries from running up cost; simple | Two requests at the same instant could make a 6th |
| Monthly cap checked against logged spend only | Also reserve cost for queued jobs | Simple and exact for what was really spent | Requests already queued can push spend a little past the cap (each can cost up to about 6 calls) |
| A failure to write the AI log fails the request | Hand out the Quest anyway | If a paid call can't be recorded, the cap and rule 8 can't be trusted | A database blip loses that Quest |
| Fake provider in all of Development | Only when no key is set | Local runs, CI and Playwright cost nothing and behave the same every time | To try the real model locally, set `Ai__Provider=Anthropic` and the key |
| Stored Quest age band stays "9-12" | Use the child's band (9-10 / 11-12) | The validator and prompt only support "9-12" today | S2.4's "same age band" needs a decision (see below) |
| Key Vault secret read at deploy time | Container Apps Key Vault reference at runtime | Matches how the database password is wired | Rotating the key needs a redeploy; the deploy fails until the secret exists |

## Known limitations and follow-ups

- **Before this merges:** Ntsika must add the `anthropic-api-key` secret to the staging Key Vault, or the staging deploy fails (command below).
- **S2.4 decision:** library matching by age band. Either record the requesting child's band on the request and match on that, or treat every Quest as 9-12 until the validator supports finer bands.
- **Suggested follow-up (not in scope):** reject digit runs, emails and URLs in "something you noticed", so a child can't send an address or phone number to the AI provider.
- The status page's live region covers the whole card. Announcing only the title and message would be cleaner.
- The favicon and PWA manifest return 404. This predates this slice.

## How to try it

**Locally (fake generator, no cost):**
1. `docker compose up -d`, `dotnet run --project backend/src/NextGenMinds.Api`, `cd frontend && npm run dev`.
2. Sign up, add a child, press "Let a child log in" and log the child in.
3. Press **New project**, pick one or two interests and press **Generate my project**. "Your project is ready!" appears within a second or two.

**Staging (real model):** add the key once, in PowerShell after `az login`. It asks for the key without showing it:

```powershell
$sub = az account show --query id -o tsv
$bytes = [System.Security.Cryptography.SHA256]::Create().ComputeHash([System.Text.Encoding]::UTF8.GetBytes($sub))
$kv = 'kv-ngm-stg-' + (-join ($bytes[0..2] | ForEach-Object { $_.ToString('x2') }))
$secure = Read-Host -AsSecureString 'Anthropic API key'
az keyvault secret set --vault-name $kv --name anthropic-api-key --value ([System.Net.NetworkCredential]::new('', $secure).Password) --output none
```

A Quest on staging costs about half a US cent. The monthly cap is US$5 (`QuestLimits__MonthlyCostCapUsd`).
