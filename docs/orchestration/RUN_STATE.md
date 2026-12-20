# Run state

Updated by the Orchestrator after every step. Read this first in every new session.

**Current milestone:** M5 — Harden and launch the pilot
**Milestone plan approved:** yes (2026-12-18)
**Slice in flight:** S5.2 (pr-open; QA loop 2 in the cloud, review not run)
**Last updated:** 2026-12-18 by Orchestrator

## Next action
S5.2 backend and frontend done (D-031, D-032); QA loop 1 FAIL fixed; PR opened at Ntsika's request with QA loop 2 continuing in the cloud and the Reviewer not yet run. Privacy notice text comes later from Ntsika (placeholder kept, rendered from one content file). Ntsika: check S5.1 on staging (limits per network, telemetry in Application Insights).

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
| S1.6 | Playwright smoke test | FE · CI | S1.5 | done | `feature/s1.6-playwright-smoke` | [#22](https://github.com/Silva3012/nextgen-minds/pull/22) | [s1.6-playwright-smoke](../slices/s1.6-playwright-smoke/) | Approved 2026-12-10; adds `@playwright/test` |
| S2.1 | Child asks for a Quest | BE · FE | M1 | done | `feature/s2.1-request-quest` | [#23](https://github.com/Silva3012/nextgen-minds/pull/23) | [s2.1-request-quest](../slices/s2.1-request-quest/) | Design screen 4; D-023, D-024 |
| S2.1b | Random interest picks | BE · FE | S2.1 | done | `feature/s2.2-review-quest` (Ntsika: same PR) | [#24](https://github.com/Silva3012/nextgen-minds/pull/24) | [s2.1b-random-interests](../slices/s2.1b-random-interests/) | Ntsika's choice 2026-12-11 |
| S2.2 | Child reviews the Quest and sends it to a parent | BE · FE | S2.1 | done | `feature/s2.2-review-quest` | [#24](https://github.com/Silva3012/nextgen-minds/pull/24) | [s2.2-review-quest](../slices/s2.2-review-quest/) | Design screen 5 |
| S2.3 | Parent approves or rejects | BE · FE | S2.2 | done | `feature/s2.3-parent-approval` | [#25](https://github.com/Silva3012/nextgen-minds/pull/25) | [s2.3-parent-approval](../slices/s2.3-parent-approval/) | Design screen 6 |
| S2.4 | Reuse approved Quests from the library | BE · FE | S2.3 | done | `feature/s2.4-library-reuse` | [#26](https://github.com/Silva3012/nextgen-minds/pull/26) | [s2.4-library-reuse](../slices/s2.4-library-reuse/) | D-025, D-026 |
| S3.1 | Child works through missions | BE · FE | M2 | done | `feature/s3.1-mission-player` | [#27](https://github.com/Silva3012/nextgen-minds/pull/27) | [s3.1-mission-player](../slices/s3.1-mission-player/) | Design screens 7, 3 |
| S3.2 | Child adds evidence | BE · FE · infra | S3.1 | done | `feature/s3.2-evidence` | [#28](https://github.com/Silva3012/nextgen-minds/pull/28) | [s3.2-evidence](../slices/s3.2-evidence/) | D-028; Azure.Storage.Blobs approved |
| S3.3 | Coach question | BE · FE | S3.1 | done | `feature/s3.3-coach-question` | [#29](https://github.com/Silva3012/nextgen-minds/pull/29) | [s3.3-coach-question](../slices/s3.3-coach-question/) | D-027: written with the Quest |
| S4.1 | Home dashboard | BE · FE | M3 | done | — (folded) | | | Ntsika 2026-12-15: skipped; most built in S3.1, levels card in S4.2, portfolio link in S4.3 |
| S4.2 | Skills and badges | BE · FE | M3 | done | `feature/s4.2-skills-badges` | [#30](https://github.com/Silva3012/nextgen-minds/pull/30) | [s4.2-skills-badges](../slices/s4.2-skills-badges/) | D-029 |
| S4.3 | My projects and PDF export | BE · FE | S4.2 | done | `feature/s4.3-my-projects-pdf` | [#31](https://github.com/Silva3012/nextgen-minds/pull/31) | [s4.3-my-projects-pdf](../slices/s4.3-my-projects-pdf/) | Design screen 8; QuestPDF approved |
| S4.4 | Parent rates a Quest | BE · FE | M3 | done | `feature/s4.4-parent-rating` | [#32](https://github.com/Silva3012/nextgen-minds/pull/32) | [s4.4-parent-rating](../slices/s4.4-parent-rating/) | |
| S5.1 | Usage, costs and limits | BE · FE | M4 | done | `feature/s5.1-usage-limits` | [#33](https://github.com/Silva3012/nextgen-minds/pull/33) | [s5.1-usage-limits](../slices/s5.1-usage-limits/) | D-030; Azure Monitor package approved |
| S5.2 | Privacy export and delete | BE · FE | S5.1 | pr-open | `feature/s5.2-privacy` | | [s5.2-privacy](../slices/s5.2-privacy/) | D-031, D-032; notice text from Ntsika later |
| S5.3 | Launch readiness | BE · FE · infra | S5.2 | todo | | | | Production env approved 2026-12-18 |

(All slices are listed in `docs/IMPLEMENTATION_PLAN.md` and added here when their milestone starts.)

## Blockers
- None.

## Decisions pending (Proposed)
- None.

## Milestone exit check (M5 — pilot launch checklist in IMPLEMENTATION_PLAN.md)
- [ ] All slices `done` (PRs merged into `develop`)
- [ ] Pilot launch checklist items all ticked
- [ ] CI green; staging deployment healthy
- [ ] Ntsika sign-off → tag `m5-done`; first production release from `main`

M4 closed 2026-12-18: S4.2–S4.4 merged (PRs 30–32; S4.1 folded), Ntsika tested on staging and signed off.

M3 closed 2026-12-15: S3.1–S3.3 merged (PRs 27–29), eval 19/20 = 95%, Ntsika checked staging on a phone and signed off.
M2 closed 2026-12-14: S2.1–S2.4 merged (PRs 23–26), Ntsika signed off.

M1 closed 2026-12-11: all slices merged (S1.1–S1.6), Ntsika checked staging and signed off. Tag `m1-done` waits for Ntsika.
M0 closed 2026-12-09: eval 17/20 = 85% (bar 80%); human ratings waived by Ntsika; PR #16 (generator v2) merged. Tag `m0-done` waits for Ntsika.
