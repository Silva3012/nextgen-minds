# Run log — S1.3 Child logs in with a PIN

Append-only, newest at the bottom.

---

## 2026-12-10 15:15 — slice started
S1.2 merged (PR #18); D-022 accepted. Orchestrator choices within D-003 and the approved plan: child cookie 60 min sliding; adult-only endpoints refuse a request carrying a child session (403 `child_session_active`), and the parent re-enters their password to return to the parent area; child Home shell lives at `/` when a child session is active.
