# Run log — S5.2 Privacy: export and delete my family

Append-only, newest at the bottom. One entry per step: handoff, QA report, review verdict, decision raised, PR, merge.

---

## 2026-12-18 13:55 — started
- S5.1 merged (PR #33); checkpoint corrected the board. Next `todo` slice: S5.2.
- Ntsika (card): **start now, privacy notice text later**. `/privacy` keeps the placeholder wording, rendered from one content file.
- Ntsika (cards): library originals deleted with the family; delete is immediate (password + DELETE); only anonymous AI cost rows kept. Recorded as [D-031](../../decisions/D-031-family-export-and-delete.md) (Accepted).
- Found while writing the brief: telemetry retention is 30 days (Log Analytics), database backups 7 days, no blob soft delete; blobs are named `{familyId}/…`; one adult per family.
