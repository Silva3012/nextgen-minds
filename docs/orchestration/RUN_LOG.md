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
