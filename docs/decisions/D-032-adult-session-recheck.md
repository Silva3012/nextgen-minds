# D-032 — How often a parent's sign-in is rechecked

**Status:** Accepted · **Date:** 2026-12-19 · **Raised by:** Backend agent · **Raised in:** S5.2
**Context:** ASP.NET Core Identity rechecks a parent's sign-in cookie against the database (the security stamp) only every
30 minutes, the default S1.1 kept to save a database read per request. Sign-out and delete-my-family both rotate or remove
the stamp, but a copy of the cookie on another device keeps working until the next recheck. After a family is deleted
that device sees empty lists and 404s, and an action such as adding a child fails with a 500 error page; no data comes
back. The API runs in South Africa North and the database in North Europe (D-018), so every recheck is a cross-region
round trip.
**Options:**
- a) Keep 30 minutes; document the window in the privacy notice and write-up.
- b) Recheck every **1 minute**: a deleted or signed-out session dies within a minute everywhere; at most one extra
  database read per parent per minute.
- c) Recheck on **every request**: no window at all; one extra cross-region database read on every parent request
  (slower pages for parents).
**Recommendation:** b). Closes the window to a minute for both delete and sign-out at a cost the pilot won't notice; c)
adds a cross-region round trip to every parent page for little extra gain.
**Decision:** b) recheck every 1 minute (Ntsika, 2026-12-19).
**Consequences:** One setting (`SecurityStampValidatorOptions.ValidationInterval`) in the Families module, in config;
an integration test that a deleted family's cookie is refused after the interval. Supersedes the 30-minute trade-off
noted in the S1.1 write-up.

[All decisions](README.md)
