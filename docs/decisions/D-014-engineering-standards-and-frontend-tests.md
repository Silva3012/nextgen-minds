# D-014 — Engineering standards and frontend unit tests

**Status:** Proposed · **Date:** 2026-12-04 · **Raised by:** Ntsika (standards), Orchestrator (test tooling)
**Context:** Ntsika requires SOLID and C#/React best practices. The standards are now in `CLAUDE.md`. Frontend logic
(polling hooks, form validation, formatting) needs unit tests faster than Playwright.
**Options:** (a) Vitest + React Testing Library — fast, fits Next.js/TypeScript (b) Jest + React Testing Library — older, slower ESM setup (c) Playwright only.
**Recommendation:** (a).
**Decision:** _Ntsika to accept._ The standards themselves apply immediately; only the test tooling waits on this.
**Consequences:** Two new dev dependencies (`vitest`, `@testing-library/react`); CI runs `npm test`.

[All decisions](README.md)
