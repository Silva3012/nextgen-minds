# Run log — S5.1 Usage, costs and limits

## 2026-12-18 — started
- M4 signed off by Ntsika (relayed 11:34 UTC). M5 plan approved by card ("Go as planned", production env included) 11:35 UTC.
- Found the API is not wired to Application Insights (resource exists in infra, no SDK). Asked Ntsika by card to add `Azure.Monitor.OpenTelemetry.AspNetCore` 1.6.0; building the rest first.
