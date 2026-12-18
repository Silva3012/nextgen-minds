# D-030 — Usage events and request limits for the pilot

**Status:** Accepted · **Date:** 2026-12-18 · **Raised by:** Orchestrator · **Raised in:** M5 plan (S5.1)
**Context:** The pilot puts the app in front of real families on a public URL with a paid AI provider. We need to know how it is used, what each Quest costs, and to stop runaway or abusive traffic.
**Options:** usage events in our own table vs only in a telemetry service; limits per child only (D-024) vs also per family and per IP.
**Recommendation / Decision (Ntsika, M5 plan card, 2026-12-18):**
- Usage events are stored in `insights.UsageEvents` (ids and kinds only, no text) **and** emitted as structured logs / telemetry. The table is the source of truth for pilot numbers; telemetry is for dashboards.
- Daily Quest requests: keep 5 per child (D-024) **and** add 10 per family per UTC day (config). The monthly US$ cap stays.
- IP rate limits on sign-in/sign-up, PIN login, Quest requests and PDF downloads, plus at most 2 PDF renders at once per API instance (ASP.NET Core rate limiting, numbers in config). 429 with `code: too_many_requests` and `Retry-After`.
- Pending uploads older than 1 hour are swept; photo and audio uploads are checked by their first bytes on confirm.
- Application Insights wiring (`Azure.Monitor.OpenTelemetry.AspNetCore`) is a separate dependency question, asked on a card on 2026-12-18.
**Consequences:** New table and background sweeper; limits live in configuration per environment; families see friendly messages, never raw errors.

[All decisions](README.md)

**Addendum (S5.1 review, 2026-12-18) — background workers:** a `BackgroundService` catches unexpected exceptions at the job/run boundary (logging the exception type and ids only) and keeps its loop alive; only `OperationCanceledException` on shutdown ends it. This is the same kind of boundary as the global HTTP exception handler, so it is the one allowed place for a broad catch in background work. Both the Quest generation worker (S2.1) and the upload sweeper (S5.1) follow it.
