# Run state

Updated by the Orchestrator after every step. Read this first in every new session.

**Current milestone:** M1 — Accounts (follow-ups S1.4, S1.5, S1.6)
**Milestone plan approved:** yes (2026-12-09)
**Slice in flight:** S1.6
**Last updated:** 2026-12-11 by Orchestrator

## Next action
S1.6 PR open, waiting for Ntsika to merge. Then: Ntsika signs off M1 (staging phone check, tag `m1-done`) and the M2 plan.

## Slices

Status: `todo` · `backend` · `frontend` · `qa` · `review` · `changes` · `blocked` · `pr-open` (waiting for Ntsika to merge) · `done` (merged into `develop`, working on staging)

Folder: `docs/slices/<slice-id>-<short-name>/` (brief, run log, write-up), linked here once the slice starts.

| ID | Slice | Parts | Depends on | Status | Branch | PR | Folder | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| S0.1 | Walking skeleton: health locally + PR CI | BE · FE · CI | — | done | `feature/s0.1-walking-skeleton` | [#4](https://github.com/Silva3012/nextgen-minds/pull/4) | [s0.1-walking-skeleton](../slices/s0.1-walking-skeleton/) | |
| S0.1b | Staging deploy | infra · CI | S0.1 | done | `feature/s0.1b-staging-deploy` | [#5](https://github.com/Silva3012/nextgen-minds/pull/5) (+ fixes #7–#10) | [s0.1b-staging-deploy](../slices/s0.1b-staging-deploy/) | Staging live; DB in North Europe (D-018) |
| S0.2 | Quest schema and validator | BE | S0.1 | done | `feature/s0.2-quest-schema` | [#6](https://github.com/Silva3012/nextgen-minds/pull/6) | [s0.2-quest-schema](../slices/s0.2-quest-schema/) | Merged |
| S0.3 | Generation pipeline | BE | S0.2 | done | `feature/s0.3-generation-pipeline` | [#13](https://github.com/Silva3012/nextgen-minds/pull/13) | [s0.3-generation-pipeline](../slices/s0.3-generation-pipeline/) | D-010 accepted: Anthropic API, Haiku 5.5 |
| S0.4 | Eval runner + human ratings | BE · QA | S0.3 | done | `feature/s0.4-eval-runner` | [#14](https://github.com/Silva3012/nextgen-minds/pull/14) | [s0.4-eval-runner](../slices/s0.4-eval-runner/) | Bar: ≥ 80%; adds request-fidelity check |
| S1.1 | Parent signs up with consent | BE · FE | M0 done | done | `feature/s1.1-parent-signup` | [#17](https://github.com/Silva3012/nextgen-minds/pull/17) | [s1.1-parent-signup](../slices/s1.1-parent-signup/) | Design screen 1; D-019, D-020 |
| S1.2 | Parent adds a child | BE · FE | S1.1 | done | `feature/s1.2-add-child` | [#18](https://github.com/Silva3012/nextgen-minds/pull/18) | [s1.2-add-child](../slices/s1.2-add-child/) | |
| S1.3 | Child logs in with a PIN | BE · FE | S1.2 | done | `feature/s1.3-child-login` | [#19](https://github.com/Silva3012/nextgen-minds/pull/19) | [s1.3-child-login](../slices/s1.3-child-login/) | Design screens 2, 3 (shell) |
| S1.4 | Parent resets a child's PIN | BE · FE | S1.3 | done | `feature/s1.4-reset-child-pin` | [#20](https://github.com/Silva3012/nextgen-minds/pull/20) | [s1.4-reset-child-pin](../slices/s1.4-reset-child-pin/) | Added after M1 |
| S1.5 | Kid mode | BE · FE | S1.3 | done | `feature/s1.5-kid-mode` | [#21](https://github.com/Silva3012/nextgen-minds/pull/21) | [s1.5-kid-mode](../slices/s1.5-kid-mode/) | Added after M1 |
| S1.6 | Playwright smoke test | FE · CI | S1.5 | pr-open | `feature/s1.6-playwright-smoke` | [#22](https://github.com/Silva3012/nextgen-minds/pull/22) | [s1.6-playwright-smoke](../slices/s1.6-playwright-smoke/) | Approved 2026-12-10; adds `@playwright/test` |

(Slices for M2–M5 are listed in `docs/IMPLEMENTATION_PLAN.md` and added here when their milestone starts.)

## Blockers
- None.

## Decisions pending (Proposed)
- None.

## Milestone exit check (M1)
- [ ] All slices `done` (PRs merged into `develop`)
- [ ] A child logs in with a PIN on a phone-width browser on staging
- [ ] CI green; staging deployment healthy
- [ ] Ntsika sign-off → tag `m1-done` on `develop`

M0 closed 2026-12-09: eval 17/20 = 85% (bar 80%); human ratings waived by Ntsika; PR #16 (generator v2) merged. Tag `m0-done` waits for Ntsika.
