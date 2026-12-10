# D-022 — Field-level error codes

**Status:** Proposed · **Date:** 2026-12-10 · **Raised by:** Reviewer · **Raised in:** S1.2
**Context:** S1.2 signals an easy PIN by starting the message in `errors.pin[0]` with `pin_too_easy: `. The frontend strips the prefix. Any other client would show it, and every new coded field error would add more string parsing. More are coming (PIN change, Quest requests).
**Options:**
- a) A 400 ValidationProblem keeps plain human messages in `errors` and adds a `fieldCodes` extension (`{ "<field>": "<code>" }`) for any field a client must recognise. Non-field failures keep the existing `code` extension (as the 409s do).
- b) Keep message prefixes. No change now; parsing grows with each new code.
**Recommendation:** a). One structured way to send codes; clients never parse text.
**Decision:** <filled in when accepted>
**Consequences:** S1.2's `pin_too_easy: ` prefix moves to `fieldCodes.pin` at the start of S1.3 (backend + frontend, one small change).

[All decisions](README.md)
