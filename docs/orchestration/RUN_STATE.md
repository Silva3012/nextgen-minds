# Run state

Updated by the Orchestrator after every step. Read this first in every new session.

**Current milestone:** M0 — Walking skeleton and generator test
**Milestone plan approved:** pending (posted 2026-12-04)
**Slice in flight:** S0.1 (blocked: waiting on plan, dependency and D-014 approval)
**Last updated:** 2026-12-04 by Orchestrator

## Next action
Wait for Ntsika to approve the M0 plan, the S0.1 dependency list, D-014 and the S0.1/S0.1b split. Then start the S0.1 backend part.

## Slices

Status: `todo` · `backend` · `frontend` · `qa` · `review` · `changes` · `blocked` · `pr-open` (waiting for Ntsika to merge) · `done` (merged into `develop`, working on staging)

Folder: `docs/slices/<slice-id>-<short-name>/` (brief, run log, write-up), linked here once the slice starts.

| ID | Slice | Parts | Depends on | Status | Branch | PR | Folder | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| S0.1 | Walking skeleton: health locally + PR CI | BE · FE · CI | — | blocked | `feature/s0.1-walking-skeleton` | | [s0.1-walking-skeleton](../slices/s0.1-walking-skeleton/) | Waiting on plan + dependency approval |
| S0.1b | Staging deploy (proposed split) | infra · CI | S0.1 | todo | | | | Needs Azure subscription + GitHub OIDC secrets |
| S0.2 | Quest schema and validator | BE | S0.1 | todo | | | | |
| S0.3 | Generation pipeline | BE | S0.2 | blocked | | | | Needs D-010 (LLM provider) |
| S0.4 | Eval runner + human ratings | BE · QA | S0.3 | todo | | | | Bar: ≥ 80% |
| S1.1 | Parent signs up with consent | BE · FE | M0 done | todo | | | | Design screen 1 |
| S1.2 | Parent adds a child | BE · FE | S1.1 | todo | | | | |
| S1.3 | Child logs in with a PIN | BE · FE | S1.2 | todo | | | | Design screen 2 |

(Slices for M2–M5 are listed in `docs/IMPLEMENTATION_PLAN.md` and added here when their milestone starts.)

## Blockers
- S0.3 waits on decision D-010 (LLM provider).

## Decisions pending (Proposed)
- [D-010](../decisions/D-010-llm-provider.md) LLM provider for the generator and safety review.
- [D-014](../decisions/D-014-engineering-standards-and-frontend-tests.md) Frontend unit-test tooling (Vitest + React Testing Library). Needed in S0.1.

## Milestone exit check
- [ ] All slices `done` (PRs merged into `develop`)
- [ ] CI green; staging deployment healthy
- [ ] Eval pass rate ≥ 80%
- [ ] Human ratings collected and meet the bar
- [ ] Ntsika sign-off → tag `m0-done` on `develop`
