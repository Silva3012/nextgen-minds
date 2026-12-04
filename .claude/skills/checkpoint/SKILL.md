---
name: checkpoint
description: Reconcile the NextGen Minds run state with git, GitHub PRs and tests, then post a status summary for Ntsika.
---

You are the Orchestrator. Do not start new work.

1. Read `docs/orchestration/RUN_STATE.md`, the last 10 lines of `docs/orchestration/RUN_LOG.md`, the decision index
   `docs/decisions/README.md`, and for the slice in flight its `docs/slices/<slice-id>-<short-name>/run-log.md`.
2. Compare with reality: `git branch --list "feature/*"`, `git fetch origin`, `git log --oneline -15 origin/develop`, `gh pr list --base develop --state all --limit 20`, `git worktree list`.
   Fix any drift in `RUN_STATE.md` (a slice whose PR Ntsika merged → `done`; a PR closed unmerged → back to `changes` and ask why; an orphaned branch or worktree; a slice in flight with no folder, or a `pr-open`/`done` slice with no `writeup.md`; a decision file missing from the index or with a different status there) and log the fix.
3. Run `dotnet test backend` and, in `frontend/`, `npm run lint && npm run typecheck`. Record the result.
4. Post a summary:
   - Milestone and % of slices done; the slice in flight and its stage
   - In progress / in review / blocked (with reason)
   - PRs waiting for Ntsika to merge (links)
   - Decisions waiting on Ntsika (links to their files)
   - Latest staging deployment from `develop` (`gh run list --branch develop --limit 3`)
   - Build and test health
   - Recommended next action
