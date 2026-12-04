# Slices

One folder per slice, named like its branch without `feature/`: `docs/slices/<slice-id>-<short-name>/`
(e.g. `s1.1-parent-signup/`). The live status of every slice is the board in
[`RUN_STATE.md`](../orchestration/RUN_STATE.md), which links to each folder.

| File | What it holds | Written |
| --- | --- | --- |
| `brief.md` | What we agreed to build: user story, acceptance criteria, scope | When the slice starts |
| `run-log.md` | That slice's history: handoffs, QA reports, review verdicts, decisions raised, PR events | After every step |
| `writeup.md` | What was built, why, how it works, trade-offs | After Reviewer APPROVE, before the PR |

Templates: [`_templates/`](_templates/). Decisions are not filed here: they live in [`docs/decisions/`](../decisions/README.md),
because most apply to the whole project. A slice's run log links to any decision it raised.
