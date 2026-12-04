# D-004 — Background generation

**Status:** Accepted · **Date:** 2026-11-24
**Decision:** `POST /quest-requests` returns `202`; a `BackgroundService` reads a `Channel<T>`; unfinished requests are re-queued on startup.
**Why:** Generation takes seconds and may retry; long HTTP requests fail on mobile data. **Revisit:** move to Azure Service Bus when volume grows.

[All decisions](README.md)
