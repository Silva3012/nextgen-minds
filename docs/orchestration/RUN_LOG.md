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
- 2026-12-04 16:30 — S0.2 — slice started (backend only) while S0.1b waits on Azure setup — [S0.2](../slices/s0.2-quest-schema/run-log.md)
- 2026-12-04 17:45 — S0.2 — PR opened; D-017 (shared Result shape) proposed — [PR #6](https://github.com/Silva3012/nextgen-minds/pull/6)
