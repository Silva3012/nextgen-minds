# Run log — S5.1 Usage, costs and limits

## 2026-12-18 — started
- M4 signed off by Ntsika (relayed 11:34 UTC). M5 plan approved by card ("Go as planned", production env included) 11:35 UTC.
- Found the API is not wired to Application Insights (resource exists in infra, no SDK). Asked Ntsika by card to add `Azure.Monitor.OpenTelemetry.AspNetCore` 1.6.0; building the rest first.
- Ntsika (card, 11:36 UTC): **approved** `Azure.Monitor.OpenTelemetry.AspNetCore` 1.6.0.

## 2026-12-18 — backend handoff
- UsageEvents (7 kinds, same unit of work), AiCallLog.QuestRequestId + per-Quest cost log/histogram, family cap 10/day (`family_daily_limit_reached`), IP rate limits (429 `too_many_requests` + Retry-After), PDF render gate (2), forwarded headers, hourly Pending-upload sweeper, magic-byte checks. 860 unit, 410 integration. Migration AddUsageEvents.
- Open: X-Forwarded-For hop count unverified on staging → switching to "rightmost public address" so no hop count is needed. App Insights wiring next (package approved).
