# D-020 — Sign-in cookie keys stored in PostgreSQL

**Status:** Accepted · **Date:** 2026-12-09 · **Raised by:** Orchestrator · **Raised in:** S1.1
**Context:** ASP.NET Core encrypts the sign-in cookie with Data Protection keys. By default they live on the container's disk, which is lost whenever staging scales to zero, so every parent would be signed out each time the app sleeps.
**Options:**
- a) Store the keys in PostgreSQL with `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore` (one small table). No extra Azure resource.
- b) Store them in Blob Storage and protect them with Key Vault. More secure at rest; two more packages and more setup.
**Recommendation:** a) for M1. The keys sit next to the data they protect, which is acceptable for staging; revisit (b) before production.
**Decision:** a) (Ntsika, 2026-12-09, with the M1 plan).
**Consequences:** New package `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore` (approved). Keys table in the `platform` schema.

[All decisions](README.md)
