# D-034 — Seeded library Quests

**Status:** Accepted · **Date:** 2026-12-20 · **Raised by:** Reviewer · **Raised in:** S5.3
**Context:** S5.3 loads approved Quests from `backend/library-seed/*.json` at API startup, so the library (D-025) is not empty on launch day. D-025 only covers library originals that a family generated and its parent approved. A seeded Quest has no family and no parent, so it needs its own owner and its own answer to domain rule 4 (schema → rules → safety → adult approval).
**Options:** (a) a system "library" family owns seeded Quests; Ntsika committing a file counts as the adult approval of the library original; every family's copy still needs its own parent's approval. (b) no seed: the library fills only from pilot families' own Quests (empty for the first weeks).
**Recommendation:** (a). It gives children a full library from day one, and no child sees a seeded Quest before their own parent approves the copy.
**Decision:** (a) — Ntsika, decision card, 2026-12-20.
1. Seeded Quests belong to a system library family with fixed ids (family `5e1f0000-0000-4000-8000-000000000001`, child `…0002`) that has **no adult and no child row**, so nobody can sign in as it. The tenant filter hides its rows from every family; only `QuestLibrary` (D-025) returns them.
2. `QuestLibrarySeeder` may bypass the tenant filter **only** to check whether a seed id is already stored. It is on the `TenantFilterBypassTests` allow-list.
3. Domain rule 4 for seeds: schema, every Quest rule and the request-fidelity check run again at load; the safety review is the eval run that wrote the file (the runner only writes Quests that passed it); Ntsika committing the file is the adult approval of the library original. Every family's copy is a Draft that its own parent must approve before the child sees it.
4. A seed's ids are a hash of the file's own `quest` JSON (compact form), so later changes to the Quest record or serializer don't seed a file twice. A unit test pins the ids.
5. Removing a file does not remove a Quest that is already loaded: retiring one is a manual step by an engineer.
**Consequences:** The system family never appears in a family export or delete (both filter on the caller's family) and never counts as a real family. Bad seed files are logged and skipped; startup never fails on them.

[All decisions](README.md)
