# Run log

Project-level events only, one line each, newest at the bottom: milestone plan approved, slice started, PR opened,
slice merged, decision accepted, milestone signed off. Each line links to the detail.
A slice's full history (handoffs, QA reports, review verdicts) lives in its own `docs/slices/<slice-id>-<short-name>/run-log.md`.

Entry format:

```
- <YYYY-MM-DD HH:MM> — <slice id, milestone or decision id> — <event> — <link>
```

---

- <date> — setup — orchestration initialised: agents backend, frontend, qa, reviewer; decisions D-001 to D-009 and D-011 to D-013 accepted, D-010 proposed — [decisions](../decisions/README.md)
- 2026-12-04 — docs — decisions split into one file each; slices get their own folders — [slices](../slices/README.md)
- 2026-12-04 14:30 — S0.1 — slice started; M0 plan, dependencies and D-014 posted for approval — [S0.1](../slices/s0.1-walking-skeleton/run-log.md)
- 2026-12-04 14:39 — M0 — milestone plan approved; S0.1 split, staging deploy becomes S0.1b; S0.1 dependencies approved — [S0.1](../slices/s0.1-walking-skeleton/run-log.md)
- 2026-12-04 14:39 — D-014 — accepted (Vitest + React Testing Library) — [D-014](../decisions/D-014-engineering-standards-and-frontend-tests.md)
- 2026-12-04 16:40 — S0.1 — PR opened — [PR #4](https://github.com/Silva3012/nextgen-minds/pull/4)
- 2026-12-04 15:35 — S0.1 — merged into develop (PR #4) — [S0.1](../slices/s0.1-walking-skeleton/run-log.md)
- 2026-12-04 15:35 — S0.1b — slice started; D-016 (staging hosting) proposed — [S0.1b](../slices/s0.1b-staging-deploy/run-log.md)
- 2026-12-04 15:26 — D-016 — accepted (SA North, public GHCR images, OIDC, Key Vault, B1ms) — [D-016](../decisions/D-016-staging-hosting.md)
- 2026-12-04 16:25 — S0.1b — PR opened — [PR #5](https://github.com/Silva3012/nextgen-minds/pull/5)
- 2026-12-04 16:30 — S0.2 — slice started (backend only) while S0.1b waits on Azure setup — [S0.2](../slices/s0.2-quest-schema/run-log.md)
- 2026-12-04 17:45 — S0.2 — PR opened; D-017 (shared Result shape) proposed — [PR #6](https://github.com/Silva3012/nextgen-minds/pull/6)
- 2026-12-04 16:50 — S0.2 — merged into develop (PR #6) — [S0.2](../slices/s0.2-quest-schema/run-log.md)
- 2026-12-08 14:53 — D-018 — accepted (staging database in North Europe) — [D-018](../decisions/D-018-staging-database-region.md)
- 2026-12-08 15:25 — S0.1b — done: staging live and healthy after fixes #7–#10 (OIDC subject, DB capacity, DB region, DB name) — [S0.1b](../slices/s0.1b-staging-deploy/run-log.md)
- 2026-12-08 16:10 — D-010 — provider spike started (Claude vs Azure OpenAI); desk research done, run pending — [findings](../spikes/d010-llm-provider/findings.md)
- 2026-12-09 07:40 — scope — isiXhosa taken out of scope for now (Quests English only); D-010 spike made English-only and resilient to timeouts — [findings](../spikes/d010-llm-provider/findings.md)
- 2026-12-09 07:50 — D-010 — accepted (Anthropic API, Claude Haiku 5.5 by default) — [D-010](../decisions/D-010-llm-provider.md)
- 2026-12-09 07:55 — S0.3 — slice started (backend only) — [S0.3](../slices/s0.3-generation-pipeline/run-log.md)
- 2026-12-09 08:40 — S0.3 — PR opened — [PR #13](https://github.com/Silva3012/nextgen-minds/pull/13)
- 2026-12-09 08:37 — D-010 — PR #12 merged into develop (spike, decision, English-only scope)
- 2026-12-09 08:55 — S0.3 — PR #13 merged into develop; first live run passed (attempt 2, US$0.0046)
- 2026-12-09 08:55 — S0.4 — slice started (backend + QA) — [S0.4](../slices/s0.4-eval-runner/run-log.md)
- 2026-12-09 10:05 — S0.4 — PR opened — [PR #14](https://github.com/Silva3012/nextgen-minds/pull/14)
- 2026-12-09 10:58 — M0 — Ntsika waived the human-ratings half of the M0 bar; eval machine half passed 17/20 (85%)
- 2026-12-09 11:44 — M1 — milestone plan approved; D-017 accepted; D-019 (staging migrations) and D-020 (data protection keys) accepted — [S1.1](../slices/s1.1-parent-signup/run-log.md)
- 2026-12-09 11:50 — S1.1 — slice started — [S1.1](../slices/s1.1-parent-signup/run-log.md)
- 2026-12-09 13:45 — S1.1 — PR opened — [PR #17](https://github.com/Silva3012/nextgen-minds/pull/17)
- 2026-12-10 14:20 — D-021 — accepted (local development migrates on start) — [D-021](../decisions/D-021-local-migrations.md)
- 2026-12-10 14:30 — S1.1 — merged into develop (PR #17) — [S1.1](../slices/s1.1-parent-signup/run-log.md)
- 2026-12-10 14:35 — S1.2 — slice started — [S1.2](../slices/s1.2-add-child/run-log.md)
- 2026-12-10 15:40 — D-022 — proposed (field-level error codes) — [D-022](../decisions/D-022-field-error-codes.md)
- 2026-12-10 15:45 — S1.2 — PR opened — [PR #18](https://github.com/Silva3012/nextgen-minds/pull/18)
- 2026-12-10 15:00 — D-022 — accepted (field-level error codes in `fieldCodes`) — [D-022](../decisions/D-022-field-error-codes.md)
- 2026-12-10 15:04 — S1.2 — merged into develop (PR #18) — [S1.2](../slices/s1.2-add-child/run-log.md)
- 2026-12-10 15:15 — S1.3 — slice started — [S1.3](../slices/s1.3-child-login/run-log.md)
- 2026-12-10 15:42 — S1.3 — PR opened — [PR #19](https://github.com/Silva3012/nextgen-minds/pull/19)
- 2026-12-10 16:11 — S1.3 — merged into develop (PR #19); all M1 slices merged — [S1.3](../slices/s1.3-child-login/run-log.md)
- 2026-12-10 16:30 — plan — S1.4 (reset a child's PIN) and S1.5 (kid mode) added after M1 at Ntsika's request; S1.4 started — [S1.4](../slices/s1.4-reset-child-pin/run-log.md)
- 2026-12-10 16:34 — S1.4 — PR opened — [PR #20](https://github.com/Silva3012/nextgen-minds/pull/20)
- 2026-12-10 16:35 — S1.6 — Ntsika chose a small Playwright smoke test now (`@playwright/test` + CI job approved)
- 2026-12-10 16:38 — S1.5 — slice started — [S1.5](../slices/s1.5-kid-mode/run-log.md)
- 2026-12-10 16:46 — S1.4 — merged into develop (PR #20) — [S1.4](../slices/s1.4-reset-child-pin/run-log.md)
- 2026-12-10 17:27 — S1.5 — PR opened — [PR #21](https://github.com/Silva3012/nextgen-minds/pull/21)
- 2026-12-11 05:24 — S1.5 — merged into develop (PR #21) — [S1.5](../slices/s1.5-kid-mode/run-log.md)
- 2026-12-11 05:30 — S1.6 — slice started — [S1.6](../slices/s1.6-playwright-smoke/run-log.md)
- 2026-12-11 05:32 — S1.6 — PR opened — [PR #22](https://github.com/Silva3012/nextgen-minds/pull/22)
- 2026-12-11 05:41 — S1.6 — merged into develop (PR #22) — [S1.6](../slices/s1.6-playwright-smoke/run-log.md)
- 2026-12-11 06:06 — M1 — Ntsika checked staging and signed off M1
- 2026-12-11 06:09 — M2 — milestone plan approved; D-023, D-024, D-025 accepted — [S2.1](../slices/s2.1-request-quest/run-log.md)
- 2026-12-11 06:20 — S2.1 — slice started — [S2.1](../slices/s2.1-request-quest/run-log.md)
- 2026-12-11 06:54 — S2.1 — PR opened — [PR #23](https://github.com/Silva3012/nextgen-minds/pull/23)
- 2026-12-11 08:27 — S2.1 — merged into develop (PR #23) — [S2.1](../slices/s2.1-request-quest/run-log.md)
- 2026-12-11 08:30 — S2.2 — slice started — [S2.2](../slices/s2.2-review-quest/run-log.md)
- 2026-12-11 08:53 — S2.2 — PR opened — [PR #24](https://github.com/Silva3012/nextgen-minds/pull/24)
- 2026-12-11 09:11 — S2.1b — slice started (random interest picks, Ntsika's choice) — [S2.1b](../slices/s2.1b-random-interests/run-log.md)
- 2026-12-11 09:20 — S2.1b — folded into PR #24 at Ntsika's request — [S2.1b](../slices/s2.1b-random-interests/run-log.md)
- 2026-12-11 10:01 — S2.2 + S2.1b — merged into develop (PR #24) — [S2.2](../slices/s2.2-review-quest/run-log.md)
- 2026-12-11 10:05 — S2.3 — slice started — [S2.3](../slices/s2.3-parent-approval/run-log.md)
- 2026-12-11 10:24 — S2.3 — reviewed (APPROVE), PR opened — [S2.3](../slices/s2.3-parent-approval/run-log.md)
- 2026-12-11 11:41 — S2.3 — merged into develop (PR #25) — [S2.3](../slices/s2.3-parent-approval/run-log.md)
- 2026-12-11 12:41 — S2.4 — D-026 accepted (one 9-12 library pool) — [D-026](../decisions/D-026-library-age-band.md)
- 2026-12-11 12:50 — S2.4 — slice started — [S2.4](../slices/s2.4-library-reuse/run-log.md)
- 2026-12-11 13:29 — S2.4 — reviewed (APPROVE), PR opened — [S2.4](../slices/s2.4-library-reuse/run-log.md)
- 2026-12-11 23:17 — S2.4 — merged into develop (PR #26); all M2 slices merged — [S2.4](../slices/s2.4-library-reuse/run-log.md)
- 2026-12-14 12:24 — M2 — signed off by Ntsika
- 2026-12-14 12:32 — M3 — plan approved (card); D-027 accepted (coach questions in the Quest) — [D-027](../decisions/D-027-coach-questions-in-quest.md)
- 2026-12-14 12:40 — S3.1 — slice started — [S3.1](../slices/s3.1-mission-player/run-log.md)
- 2026-12-14 13:02 — S3.1 — reviewed (APPROVE), PR opened — [S3.1](../slices/s3.1-mission-player/run-log.md)
