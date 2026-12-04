# D-013 — Vertical slices

**Status:** Accepted · **Date:** 2026-11-24 · **Raised by:** Ntsika · **Supersedes:** the "branch per task" part of D-011
**Decision:** Work is planned and delivered as vertical slices. Each slice is one `feature/<slice-id>-<short-name>` branch from `develop`
containing backend, frontend and tests, delivered as one PR into `develop`. Backend (`backend/`) and frontend (`frontend/`) live in one repo, laid out like Silvano Commerce (`backend/`, `frontend/`, `infra/`, `docs/`, `scripts/`, `.github/workflows/`).
Inside a slice the order is Backend (contract first) → Frontend → QA → Reviewer; one slice in flight at a time.
**Consequences:** Every merge is demoable on staging; no half-built features on `develop`. Backend and frontend don't run in
parallel within a slice. M0 is a walking skeleton + generator spike rather than user-facing slices.

[All decisions](README.md)
