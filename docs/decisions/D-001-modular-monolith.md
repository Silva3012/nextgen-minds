# D-001 — Modular monolith on .NET 10

**Status:** Accepted · **Date:** 2026-11-24
**Context:** One developer, a pilot of 10–20 families.
**Decision:** One deployable ASP.NET Core app with modules (Families, Quests, Missions, Portfolio, Insights); no cross-module table access.
**Consequences:** Simple to run and deploy; modules can be split later if one needs to scale on its own.

[All decisions](README.md)
