# Run log — S1.5 Kid mode

Append-only, newest at the bottom.

---

## 2026-12-10 17:30 — slice started
Closes S1.3's known gap (a child could log out, then open the parent area). Design: a third signed cookie marks the browser as in kid mode; adult-only endpoints refuse it until the parent signs in with their password. Branch from `develop` while S1.4 (PR #20) waits for merge.
