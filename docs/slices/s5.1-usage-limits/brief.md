# Brief — S5.1 Usage, costs and limits

| | |
| --- | --- |
| Branch | `feature/s5.1-usage-limits` |
| Milestone | M5 — Harden and launch the pilot |
| Depends on | M4 (merged) |
| Relevant decisions | [D-024](../../decisions/D-024-ai-cost-limits.md) (limits), [D-028](../../decisions/D-028-evidence-uploads.md) (evidence), D-030 (this slice) |
| Design screen | none (states only) |
| Dependency | `Azure.Monitor.OpenTelemetry.AspNetCore` 1.6.0 — **pending Ntsika's card**. Build everything else first; wire it last behind config (no-op when `APPLICATIONINSIGHTS_CONNECTION_STRING` is absent, which it is locally and in CI). ASP.NET Core rate limiting is in the shared framework (no package). |

**User story:** As the person paying for the pilot, I can see how the app is used and what each Quest costs, and the app protects itself (and my AI budget) from runaway use, while families get a friendly message instead of an error.

## Acceptance criteria
- **Usage events** (Insights module): `insights.UsageEvents` rows (Id, FamilyId, ChildId?, Kind, SubjectId?, OccurredAt) for: QuestGenerated, QuestApproved, QuestRejected, MissionFinished, EvidenceAdded (confirmed), ProjectFinished, QuestRated. No free text, no names. Written by the module where the fact happens through one small public interface (e.g. `IUsageEvents.RecordAsync(kind, …)` in Insights; callers depend on the interface only). Recording must never fail the user's action (catch narrowly? — no: use the same DbContext SaveChanges in the same unit of work where possible; explain).
- Each event is also emitted as a structured log (`"Usage {Kind} family {FamilyId}"`, ids only) and, when App Insights is configured, as telemetry (custom event or OTel log/metric — whatever the Azure Monitor distro supports cleanly).
- **AI cost per Quest:** `AiCallLog` already has cost per call; add the Quest id link if missing, and a log/metric `Quest {QuestId} cost {CostUsd}` when generation finishes (sum of its calls incl. retries and safety review). A small admin-free way to read it: a SQL view or a documented query in the write-up is enough (no admin UI).
- **Family daily cap:** max 10 Quest requests per family per UTC day (config `QuestLimits:RequestsPerFamilyPerDay`, default 10), checked with the existing per-child 5/day and monthly $ cap; refused with 429-style problem code `family_daily_limit_reached` (reuse the existing status/shape of `daily_limit_reached` — check what S2.1 returns). Library reuse counts as before (D-025: counts toward daily, not monthly).
- **Rate limits** (ASP.NET Core `AddRateLimiter`, partitioned by client IP; trust `X-Forwarded-For` only from the Container Apps ingress — check forwarded-headers setup and explain): parent sign-in + sign-up (e.g. 10/min/IP), child PIN login (e.g. 20/min/IP; the per-child PIN lockout stays), Quest request + regenerate (e.g. 10/min/IP), PDF downloads (e.g. 5/min/IP) **plus** a process-wide concurrency limit of 2 PDF renders (queue a few, then 429). Numbers in config. Rejections return 429 ProblemDetails with `code: "too_many_requests"` and `Retry-After`. Tests can raise/disable limits via config.
- **Upload cleanup:** a `BackgroundService` (scope per run, `TimeProvider`, `PeriodicTimer`, e.g. hourly) deletes Pending evidence older than 1 hour: blob (if any) then row. Logs counts only. Safe with multiple instances? (staging is single-instance; make the delete conditional so two runs can't double-delete harmfully.)
- **JPEG check:** on confirm, read the first bytes of a photo blob (a ranged download, e.g. 16 bytes) and refuse (`upload_invalid`, blob deleted) unless it starts with the JPEG magic `FF D8 FF`. Audio: check known magic for the types we accept (webm `1A 45 DF A3`, ogg `OggS`, mp4/m4a `ftyp` at offset 4) or document why not.
- **Frontend:** a friendly "That's enough new projects for today. Come back tomorrow!" for both daily limits on the child's new-project flow (one exists for `daily_limit_reached`; extend to the family code), and a generic "Slow down a little and try again in a minute." for 429 `too_many_requests` on sign-in, PIN, new project and PDF (PDF is a plain link → the API returns 429; acceptable for a link to show the browser's response? No: make the PDF link route through a tiny handler or accept — choose the simplest that doesn't show raw JSON to a child; explain).

## Out of scope
Admin dashboard, alerting rules in Azure, per-user analytics UI, changing the monthly cap values, production infra (S5.3).
