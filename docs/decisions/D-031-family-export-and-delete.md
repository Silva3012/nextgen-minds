# D-031 — What "delete my family" deletes, and how

**Status:** Accepted · **Date:** 2026-12-18 · **Raised by:** Orchestrator · **Raised in:** S5.2
**Context:** S5.2 adds export-my-family and delete-my-family (POPIA). Deleting a family touches data other families use (approved
Quests in the shared library, D-025, and the ratings pooled on them) and records the pilot needs (AI cost logs, D-024/D-030).
Some copies of the data also live outside our tables: Application Insights telemetry (Log Analytics workspace, 30-day
retention) and PostgreSQL point-in-time backups (7 days).
**Options:**
- Library originals: a) delete them with the family; b) keep the content in the library with the family link removed.
- Flow: a) immediate, after password re-entry and typing DELETE; b) 7-day grace period with a scheduled job.
- Kept records: a) keep only AiCallLog rows (tokens, cost, model, no family or child; their request link points at a deleted
  row); b) delete those too.
**Recommendation:** a / a / a. "Delete means delete" is the simplest promise to keep and explain; other families' library
copies are their own rows, so nothing of theirs breaks; cost rows hold no personal data and keep the pilot's spend honest.
**Decision:** a / a / a (Ntsika, S5.2 decision card, 2026-12-18).
- Delete removes, at once and for good: the family, the adult's sign-in (Identity user, claims, logins, tokens), children,
  Quest requests (incl. "something I noticed" text), Quests incl. approved library originals, assignments and mission
  progress, evidence rows **and** files (every blob under `{familyId}/`), reflections, mission confirmations, ratings the
  family gave, and usage events. The adult is signed out and every child and kid-mode cookie stops working.
- Other families' library copies stay (separate rows with their own content). Their ratings of a deleted original stay
  attached to their own copy; the original simply stops being offered.
- Kept: `insights.AiCallLogs` rows (no personal data). Not deletable by us, and stated in the privacy notice: telemetry with
  ids only expires after 30 days; database backups expire after 7 days.
- Export is one ZIP the adult downloads: `family.json` (everything above that is about the family, never a PIN hash, lock
  state or another family's data) plus the evidence files.
**Consequences:** Each module exposes a small public contributor for export and delete (no module reads another's tables);
the delete runs blobs first, then all rows in one transaction, so a failed run can be retried. No undo.

[All decisions](README.md)
