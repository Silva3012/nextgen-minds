# S5.1 — Usage, costs and limits

| | |
| --- | --- |
| Milestone | M5 — Harden and launch the pilot |
| Branch / PR | `feature/s5.1-usage-limits` / see PR |
| User story | As the person paying for the pilot, I can see how the app is used and what each Quest costs, and the app protects itself and my AI budget from runaway use, while families get a friendly message instead of an error. |
| Relevant decisions | [D-030](../../decisions/D-030-usage-and-limits.md) (new, with a worker addendum), [D-024](../../decisions/D-024-ai-cost-limits.md), [D-028](../../decisions/D-028-evidence-uploads.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| New dependency | `Azure.Monitor.OpenTelemetry.AspNetCore` 1.6.0. Ntsika approved it by card on 2026-12-18. Rate limiting is built into ASP.NET Core. |

## What was built

- **User-visible:**
  - **Limits on new projects.** After 10 new projects in a day across the whole family (or 5 for one child, as before), the child sees "That's all the new projects for today. Come back tomorrow!".
  - **Slow-down messages.** Too many attempts in a minute show "Slow down a little and try again in a minute." on sign-in, sign-up, PIN entry, new project, new idea and PDF download. The PIN slow-down message is different from the PIN lockout message.
  - **PDF links.** They now fetch the file first and only then start the download, so a refusal shows as a message under the link instead of raw text.
- **Backend:**
  - **Insights:** `insights.UsageEvents` (ids and a kind only) behind `IUsageEvents`. `AiCallLogs.QuestRequestId` links each AI call to its request, and `IQuestCostReporter` logs the cost of each Quest. A `NextGenMinds.Usage` meter counts events and records cost.
  - **Quests:** the family daily cap (`DailyLimitRule`, `QuestLimits:RequestsPerFamilyPerDay` = 10).
  - **Shared/RateLimiting:**
    - per-IP limits, set under `RateLimits` in config;
    - `ClientIpResolver`, which takes the rightmost public address in `X-Forwarded-For`;
    - 429 `too_many_requests` responses with `Retry-After`.
  - **Portfolio:**
    - a PDF render gate allowing 2 at once;
    - `PendingUploadSweeper`, which runs hourly and removes uploads still Pending after 60 minutes;
    - `EvidenceSignatures`, which checks the first 16 bytes of an upload, read with a byte-range request.
  - **Program.cs:** wires Application Insights only when `APPLICATIONINSIGHTS_CONNECTION_STRING` is set.
  - **Infra:** the API container gets that connection string.
  - **Migration:** `AddUsageEvents`.
- **Frontend:**
  - `toLimitMessage` (Quests) and `isTooManyRequests`/`slowDownMessage` (Families and child sessions).
  - `PdfDownloadLink`, now a client component, which fetches the PDF and turns it into a download, keeping the server's filename.
  - The regenerated client.
- **Tests:**
  - Unit (880): limit maths, magic bytes, client IP parsing, the render gate, config validation, the sweeper's loop, and the AI call link.
  - Integration (411):
    - every usage event kind, including double taps and edits;
    - Quest cost;
    - the family cap on new projects, new ideas and library reuse;
    - each rate-limited route;
    - spoofed `X-Forwarded-For`;
    - the sweeper;
    - files with the wrong signature.
  - Vitest (211).
  - Playwright `s5.1-friendly-limits.spec.ts`, with API replies faked, checks the friendly messages. The full e2e suite passed 18 of 18, twice.

## Why

The pilot puts the app in front of real families, on a public URL, with a paid AI provider. Before launch we need three things:
- **Numbers:** how many Quests were made, approved, finished and rated, and what each one cost.
- **Protection:** against floods (password and PIN guessing, scripted generation) and against one family using up the monthly AI budget.
- **Clean-up:** the M3 follow-ups for abandoned uploads and fake files.

These are in the M5 plan (S5.1) and in D-030.

## How it works

### Data flow

- **Usage events.** Each module calls `IUsageEvents.RecordAsync` at the moment the fact becomes true.

  | Event | Where | Recorded when |
  | --- | --- | --- |
  | Quest generated | Quests processor | in the same save as the Quest |
  | Quest approved / rejected | Approvals | inside the approval transaction |
  | Mission finished, project finished | Missions | only when a row was really inserted or updated |
  | Evidence added | Portfolio confirm | only when Pending changed to Ready |
  | Quest rated | Ratings | first rating only |

  The event is saved in the caller's unit of work, so the table is exactly as true as the action and is the source of truth. A log line and a metric are emitted when the event is staged. If the commit then fails, telemetry may show one extra event that the table doesn't have; the doc comment says so.
- **Quest cost.** `QuestRequestProcessor` sets an ambient `AiCallCorrelation` (an `AsyncLocal`) around the AI pipeline. `DbAiCallLogger` stamps `QuestRequestId` on every call: generation, retries and safety review. When the pipeline finishes, `IQuestCostReporter` adds up the cost and logs `Quest {QuestId} cost {CostUsd}`, plus a histogram. The ambient value keeps ids out of the singleton AI types; their shapes are pinned to "no identifier" by privacy tests. To get cost per Quest in SQL:

  ```sql
  SELECT q."Id" AS quest_id, SUM(l."CostUsd") AS cost_usd
  FROM quests."Quests" q
  JOIN insights."AiCallLogs" l ON l."QuestRequestId" = q."QuestRequestId"
  GROUP BY q."Id";
  ```

  AI calls made before this slice have no link. Library copies cost nothing.
- **Daily caps.** `DailyRequestLimit` counts the child's and the family's requests for the current UTC day, on new requests, regenerate and library reuse. The child's own limit is reported first. Both return 429 with the same friendly title.
- **Rate limits.**
  - Middleware order: client IP, then the exception handler, then the rate limiter, then authentication.
  - Each limit is a fixed window per client address.

    | Route | Limit per minute |
    | --- | --- |
    | Sign-in and sign-up | 10 |
    | PIN | 20 |
    | New project and new idea (shared) | 10 |
    | PDFs | 5 |

  - A PDF endpoint filter, which runs after authorisation, allows 2 renders at once and queues 3. Beyond that it returns 429 with `Retry-After: 5`.
  - Development sets every limit to 100000 a minute, so local runs and e2e never trip them.
- **Client address.**
  - In Azure the path is: browser, then the public web ingress (which appends the browser's IP to `X-Forwarded-For`), then the Next.js rewrite (which passes the header through unchanged; checked in Next 16.5 source), then the internal API ingress.
  - `ClientIpResolver` walks the header from the right, skips private, loopback, link-local, unique-local and CGNAT addresses, and takes the first public one. Anything a client types on the left is ignored.
  - This needs `Proxy:TrustForwardedFor`, which is off in Development.
- **Sweeper.**
  1. Every hour it takes a batch of Pending rows older than 60 minutes.
  2. For each row it runs `DELETE … WHERE Status='Pending' … RETURNING BlobName` in a transaction, deletes the blob, then commits.
  3. If storage fails, the delete rolls back and the next sweep retries.
  4. Two instances can't remove the same row twice.
  5. Unexpected errors are logged by type and the loop continues (D-030 addendum).
- **File signatures.** On confirm, the API reads the first 16 bytes:

  | Type | Must start with |
  | --- | --- |
  | JPEG | `FF D8 FF` |
  | webm | `1A 45 DF A3` |
  | ogg | `OggS` |
  | mp4/m4a | `ftyp` at offset 4 |

  On a mismatch it deletes the blob and returns 400 `upload_invalid`.

### Key files

| File | Role |
| --- | --- |
| `Modules/Insights/IUsageEvents.cs`, `DbUsageEvents.cs`, `UsageMetrics.cs` | Usage events, logs and the meter |
| `Shared/Ai/AiCallCorrelation.cs`, `Modules/Insights/QuestCostReporter.cs` | Linking AI calls to a request, and cost per Quest |
| `Modules/Quests/Requests/DailyLimitRule.cs`, `DailyRequestLimit.cs` | Child and family daily caps |
| `Shared/RateLimiting/*` | Policies, 429 shape, `ClientIpResolver` |
| `Modules/Portfolio/Pdf/PdfRenderGate.cs` | At most 2 PDF renders at once |
| `Modules/Portfolio/Evidence/PendingUploadSweeper.cs`, `PendingUploadCleanup.cs`, `EvidenceSignatures.cs` | Upload clean-up and file checks |
| `frontend/features/portfolio/projects/components/PdfDownloadLink.tsx` | Fetch-then-download PDF link |

### Domain and safety rules enforced

- **Rule 8 (log every AI call):** every call now also carries its request id, so cost per Quest is exact.
- **Rule 6 (minimal child data):** events hold ids and a kind, never text or names. Log templates hold ids, counts and costs only. Telemetry goes only to the project's own Application Insights. Outgoing Blob calls have their SAS signatures redacted by the Azure SDK and OpenTelemetry defaults; check this once on staging.
- **Rule 5 (children never hold real credentials):** PIN guessing is now slowed per IP as well as locked per child.
- **Evidence:** a photo must really be a JPEG and audio must match its type before it counts toward Finish.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Usage events in our own table plus telemetry | Telemetry only | Exact pilot numbers with plain SQL; telemetry gives dashboards | One more table. Telemetry can count an event whose commit failed. |
| Ambient `AiCallCorrelation` | Pass the request id through the AI types | Keeps ids out of the AI-facing types and providers | Ambient state needs care. It is scoped and unit-tested. |
| Rate limits kept in each instance's memory | Redis or a shared store | No new infrastructure; staging and the pilot run one instance | With more instances each one counts separately. Revisit when scaling out. |
| Rightmost public address in `X-Forwarded-For` | A fixed hop count | Doesn't depend on counting proxies we can't see from here | If no public address appears, everyone shares the ingress bucket. **Check on staging** that two networks get separate limits. |
| PDF fetched, then downloaded from a blob URL | A plain link | A 429 shows a friendly message instead of raw text | A little client code, using `fetch` rather than the typed client because it's a binary file. Don't copy this for JSON endpoints. |
| Worker catches at the run boundary | Narrow filter list | An hourly bug must not take the app offline (D-030 addendum) | Bugs show up as warnings instead of crashes. Watch the logs. |
| App Insights connection string as a plain env var | A Container Apps secret | Microsoft documents it as not secret; it can only send data | None of note. |

## Known limitations and follow-ups

- **Verify the client address on staging.** Sign in from two different networks, for example Wi-Fi and mobile data. Each should get its own limit.
- **Verify telemetry on staging.** In Application Insights, check that requests, usage traces and the cost metric arrive, and that dependency URLs don't show a SAS `sig`.
- **No library-copy event.** A Quest copied from the library records no usage event. Add `QuestCopiedFromLibrary` if reuse numbers matter.
- **Late first sweep.** Staging scales to zero, so the first sweep runs an hour after the app starts.
- **Possible flaky test.** `ChildSessionEndpointTests.Logs_AfterChildLoginsAndFailures_ContainNoPinsOrNames` failed once under a full parallel run and then passed. It may be unstable under load; watch CI.

## How to try it

- **Locally:** run `docker compose up -d`, then the API and the web app. To see the limits, lower them in `appsettings.Development.json`, for example `RateLimits:SignIn:PermitLimit` 3, then sign in four times in a minute.
- **Staging, after merge:**
  1. Make a project, finish a mission and rate it.
  2. Run `SELECT "Kind", count(*) FROM insights."UsageEvents" GROUP BY 1;` and run the cost query above.
  3. In Application Insights, look for the `Usage …` traces and the `nextgenminds.quest.cost` metric.
