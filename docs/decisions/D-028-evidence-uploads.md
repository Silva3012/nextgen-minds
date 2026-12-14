# D-028 — Evidence uploads

**Status:** Accepted · **Date:** 2026-12-14 · **Raised by:** Orchestrator · **Raised in:** M3 plan (S3.2)
**Context:** Children add photos of their work and voice notes to each mission, from budget phones on mobile data. Domain rule 6: no photos of the child; evidence is of the work. Domain rule 2: a Quest is complete only with evidence from all four pillars.
**Options:**
- a) Direct browser → Blob upload with a short-lived, create-only SAS for one blob; the API records and then confirms each upload (checks the blob's real size and type). Photos are resized and re-encoded in the browser. Finish needs at least one photo or voice note. No AI image check.
- b) Upload through the API (simpler auth, but every byte passes through the API container and its memory).
- c) As a), plus an AI check that a photo shows no person.
**Recommendation:** a).
**Decision:** a) (Ntsika, M3 plan decision card, 2026-12-14; `Azure.Storage.Blobs` approved there).
**Consequences:**
- SAS signed with the storage account key, held as a Container App secret (Bicep `listKeys`; no role assignment needed for the deploy identity). Upload SAS: create only (no overwrite), 5 minutes, one blob. Read SAS for showing evidence: read only, 5 minutes, one blob.
- Blob names hold only ids (`{familyId}/{assignmentId}/{evidenceId}`), never names.
- Limits: photo JPEG ≤ 2 MB (browser resizes to ≤ 1600 px, which also strips EXIF/location); voice note ≤ 60 s and ≤ 3 MB; at most 3 photos and 2 voice notes per mission.
- Rule 6 is helped, not guaranteed: the prompt asks for photos of the work (generator v2), the camera button says "Photo of your work, not you", the child can remove a photo, and parents see all evidence (M4).
- Deleting evidence on request and retention are S5.2.

[All decisions](README.md)
