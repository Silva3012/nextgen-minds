# D-003 — Authentication

**Status:** Accepted · **Date:** 2026-11-24
**Decision:** Adults use ASP.NET Core Identity with cookies. Next.js rewrites `/api/*` to the API so the browser sees one origin.
Children get a separate short-lived cookie (`ChildId` claim) issued by PIN only when an adult session exists in the same browser; 5 wrong PINs → 10-minute lockout.
**Why:** No tokens in browser storage; children never hold real credentials.

[All decisions](README.md)
