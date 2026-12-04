# Run state

Updated by the Orchestrator after every step. Read this first in every new session.

**Current milestone:** M0 — Walking skeleton and generator test
**Milestone plan approved:** yes (2026-12-04)
**Slice in flight:** S0.1b (backend)
**Last updated:** 2026-12-04 by Orchestrator

## Next action
S0.1b in progress on the recommended D-016 option. Ntsika accepts D-016; after the PR, Ntsika runs `infra/setup-azure.sh` and adds three GitHub secrets.

## Slices

Status: `todo` · `backend` · `frontend` · `qa` · `review` · `changes` · `blocked` · `pr-open` (waiting for Ntsika to merge) · `done` (merged into `develop`, working on staging)

Folder: `docs/slices/<slice-id>-<short-name>/` (brief, run log, write-up), linked here once the slice starts.

| ID | Slice | Parts | Depends on | Status | Branch | PR | Folder | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| S0.1 | Walking skeleton: health locally + PR CI | BE · FE · CI | — | done | `feature/s0.1-walking-skeleton` | [#4](https://github.com/Silva3012/nextgen-minds/pull/4) | [s0.1-walking-skeleton](../slices/s0.1-walking-skeleton/) | |
| S0.1b | Staging deploy | infra · CI | S0.1 | backend | `feature/s0.1b-staging-deploy` | | [s0.1b-staging-deploy](../slices/s0.1b-staging-deploy/) | Needs D-016 + Azure setup script run by Ntsika |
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
- [D-016](../decisions/D-016-staging-hosting.md) Staging hosting on Azure (raised in S0.1b).

## Milestone exit check
- [ ] All slices `done` (PRs merged into `develop`)
- [ ] CI green; staging deployment healthy
- [ ] Eval pass rate ≥ 80%
- [ ] Human ratings collected and meet the bar
- [ ] Ntsika sign-off → tag `m0-done` on `develop`
