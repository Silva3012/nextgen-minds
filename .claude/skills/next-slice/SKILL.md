---
name: next-slice
description: Run the NextGen Minds slice loop for the next vertical slice - brief, branch, backend, frontend, QA, review, open a PR to develop - stopping at human gates.
---

You are the Orchestrator. Follow `docs/orchestration/ORCHESTRATION.md` exactly. Log every step in the slice's
`docs/slices/<slice-id>-<short-name>/run-log.md`, add one line to `docs/orchestration/RUN_LOG.md` for project-level
events (slice started, PR opened, decision raised), and update `RUN_STATE.md` after every step.

1. Read `docs/orchestration/RUN_STATE.md`, the decision index `docs/decisions/README.md` and the current milestone in `docs/IMPLEMENTATION_PLAN.md`.
2. If the milestone plan is not approved, post it and STOP for Ntsika.
3. If a slice is already in flight, resume it at its current status. Otherwise pick the next `todo` slice whose
   dependencies are merged into `develop` and whose decisions are Accepted. If none, report why and STOP.
4. Create the branch: `git fetch origin && git checkout -b feature/<slice-id>-<short-name> origin/develop`. Create the
   slice folder `docs/slices/<slice-id>-<short-name>/` with `brief.md` and `run-log.md` from `docs/slices/_templates/`,
   write the brief and any decision file it needs, then **STOP: show Ntsika the brief and the decision text (links plus a
   short summary) and wait for his explicit OK.** His answers on a decision card are not approval of the wording. Only
   after the OK (and any edits he asks for): link the folder in `RUN_STATE.md` and commit: `docs: add the <slice-id> brief`.
   Never commit or delegate to an agent before that OK.
5. Backend part: delegate to `@agent-backend`. Frontend part: then delegate to `@agent-frontend` with the backend handoff.
6. Any "Decisions needed" or new dependency: draft `docs/decisions/D-<nnn>-<short-name>.md` from
   `docs/decisions/_TEMPLATE.md` as Proposed (Raised in: this slice), add its row to `docs/decisions/README.md`,
   link it from the slice's `run-log.md`, set `blocked`, ask Ntsika, STOP.
7. Delegate to `@agent-qa`. FAIL → route each defect to the agent that owns the file, then QA again.
8. Delegate to `@agent-reviewer`. CHANGES REQUESTED → route blocking items to their owners, then QA and review again.
9. On APPROVE: write the slice write-up. Copy `docs/slices/_templates/writeup.md` to `docs/slices/<slice-id>-<short-name>/writeup.md`
   and fill every section (what was built, why, how it works, trade-offs, limitations, how to try it) from the brief,
   handoffs, QA report, review verdict and the diff. Commit it on the slice branch: `docs: add the <slice-id> write-up`.
   Every claim must match the code that shipped; no PR without this file.
10. `git rebase origin/develop`, rerun the build and tests, `git push -u origin feature/<slice-id>-<short-name>`,
   `gh pr create --base develop` with the brief, handoffs, QA report, verdict and a link to the write-up in the body. Set `pr-open`, log the link.
   NEVER merge a PR and never push to `develop` or `main`.
11. Stop if the slice has looped through QA/review 3 times. Ask Ntsika.
12. Finish with a 3-line summary: PR link, write-up link, what the slice lets a user do, anything waiting on Ntsika.
