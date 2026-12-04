# Run state

Updated by the Orchestrator after every step. Read this first in every new session.

**Current milestone:** M0 — Walking skeleton and generator test
**Milestone plan approved:** no
**Slice in flight:** none
**Last updated:** <date> by Orchestrator

## Next action
Post the M0 plan (slices below) to Ntsika for approval.

## Slices

Status: `todo` · `backend` · `frontend` · `qa` · `review` · `changes` · `blocked` · `pr-open` (waiting for Ntsika to merge) · `done` (merged into `develop`, working on staging)

Folder: `docs/slices/<slice-id>-<short-name>/` (brief, run log, write-up), linked here once the slice starts.

| ID | Slice | Parts | Depends on | Status | Branch | PR | Folder | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| S0.1 | Walking skeleton: health on staging | BE · FE · CI/infra | — | todo | | | | Needs Azure subscription + GitHub secrets |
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
