# D-005 — AI output handling

**Status:** Accepted · **Date:** 2026-11-24
**Decision:** Generator uses the provider's structured/JSON-schema output; `QuestValidator` applies deterministic rules; failures are fed back for up to 3 attempts; a second model call performs a safety review; prompts are versioned files.
**Why:** Model output is untrusted input; safety rules must be testable.

[All decisions](README.md)
