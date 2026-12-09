# Run state

Updated by the Orchestrator after every step. Read this first in every new session.

**Current milestone:** M0 — Walking skeleton and generator test
**Milestone plan approved:** yes (2026-12-04)
**Slice in flight:** S0.3
**Last updated:** 2026-12-08 by Orchestrator

## Next action
S0.3 PR #13 open (needs #12 first). Next: Ntsika runs the GenerateQuest tool once with his key; then S0.4.

## Slices

Status: `todo` · `backend` · `frontend` · `qa` · `review` · `changes` · `blocked` · `pr-open` (waiting for Ntsika to merge) · `done` (merged into `develop`, working on staging)

Folder: `docs/slices/<slice-id>-<short-name>/` (brief, run log, write-up), linked here once the slice starts.

| ID | Slice | Parts | Depends on | Status | Branch | PR | Folder | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| S0.1 | Walking skeleton: health locally + PR CI | BE · FE · CI | — | done | `feature/s0.1-walking-skeleton` | [#4](https://github.com/Silva3012/nextgen-minds/pull/4) | [s0.1-walking-skeleton](../slices/s0.1-walking-skeleton/) | |
| S0.1b | Staging deploy | infra · CI | S0.1 | done | `feature/s0.1b-staging-deploy` | [#5](https://github.com/Silva3012/nextgen-minds/pull/5) (+ fixes #7–#10) | [s0.1b-staging-deploy](../slices/s0.1b-staging-deploy/) | Staging live; DB in North Europe (D-018) |
| S0.2 | Quest schema and validator | BE | S0.1 | done | `feature/s0.2-quest-schema` | [#6](https://github.com/Silva3012/nextgen-minds/pull/6) | [s0.2-quest-schema](../slices/s0.2-quest-schema/) | Merged |
| S0.3 | Generation pipeline | BE | S0.2 | pr-open | `feature/s0.3-generation-pipeline` | [#13](https://github.com/Silva3012/nextgen-minds/pull/13) | [s0.3-generation-pipeline](../slices/s0.3-generation-pipeline/) | D-010 accepted in PR #12 (Haiku 5.5) |
| S0.4 | Eval runner + human ratings | BE · QA | S0.3 | todo | | | | Bar: ≥ 80% |
| S1.1 | Parent signs up with consent | BE · FE | M0 done | todo | | | | Design screen 1 |
| S1.2 | Parent adds a child | BE · FE | S1.1 | todo | | | | |
| S1.3 | Child logs in with a PIN | BE · FE | S1.2 | todo | | | | Design screen 2 |

(Slices for M2–M5 are listed in `docs/IMPLEMENTATION_PLAN.md` and added here when their milestone starts.)

## Blockers
- S0.3 waits on decision D-010 (LLM provider).

## Decisions pending (Proposed)
- [D-010](../decisions/D-010-llm-provider.md) LLM provider for the generator and safety review.
- [D-017](../decisions/D-017-shared-result-shape.md) Shared Result shape (raised in S0.2; does not block its PR).

## Milestone exit check
- [ ] All slices `done` (PRs merged into `develop`)
- [x] CI green; staging deployment healthy (2026-12-08)
- [ ] Eval pass rate ≥ 80%
- [ ] Human ratings collected and meet the bar
- [ ] Ntsika sign-off → tag `m0-done` on `develop`
