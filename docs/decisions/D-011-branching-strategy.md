# D-011 — Branching strategy

**Status:** Accepted · **Date:** 2026-11-24 · **Raised by:** Ntsika
**Decision:** Each task is a `feature/<task-id>` branch from `develop`. PRs target `develop`, the default branch. Only Ntsika merges PRs;
agents and the Orchestrator never merge and never push to `develop` or `main`. `develop` and `main` are protected (PR + passing CI).
**Consequences:** Agent worktrees start from `develop` automatically. A task is `done` only once its PR is merged.

[All decisions](README.md)
