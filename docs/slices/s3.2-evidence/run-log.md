# Run log — S3.2 Child adds evidence

Append-only, newest at the bottom.

---

## 2026-12-14 — slice started
PR #27 (S3.1) merged. D-028 recorded from the M3 plan card (direct-to-Blob SAS uploads, Finish needs evidence, `Azure.Storage.Blobs` approved). Branch from `develop`.

## 2026-12-14 — backend handoff (done)
- Portfolio module (`portfolio.Evidence` as `StoredEvidence`, `portfolio.Reflections`), `IEvidenceStorage` on `Azure.Storage.Blobs` 12.30.2. Missions owns `IMissionEvidence` (Finish rule, implemented by Portfolio) and exposes `IMissionLookup`; Missions never references Portfolio (boundary test).
- `POST /evidence/upload-url` → 201 `{evidenceId,uploadUrl,expiresAt,headers}` | 400 fieldCodes (`kind_invalid`,`content_type_not_allowed`,`size_required`,`size_too_large`) | 404 `mission_not_found` | 409 `mission_not_open`/`evidence_limit`. Photo `image/jpeg` ≤ 2 MiB; audio webm/mp4/ogg ≤ 3 MiB.
- `POST /evidence/{id}/confirm` → 200 EvidenceView (idempotent) | 400 `upload_invalid` | 404 `evidence_not_found` | 409 `evidence_limit`. `GET /assignments/{id}/missions/{key}/evidence` → `{items, reflection}`. `DELETE /evidence/{id}` → 204 | 409 `mission_not_open`/`evidence_required` (last item on a Done mission). `PUT …/reflection` `{text}` → 204 | 400 `reflection_too_long`/`reflection_not_allowed`/`reflection_personal_details`. Finish → 409 `evidence_required`.
- Browser PUT with the returned headers only. SAS `cw`, 5 min, one blob `{familyId}/{assignmentId}/{evidenceId}`. Local/CI Azurite CORS set by the API in Development.
- Infra: `evidence` container, blob CORS for the web URL, `blob-connection` secret from `listKeys()` → `ConnectionStrings__Blob`; CI e2e Azurite service. Nothing for Ntsika to do. Bicep compiles.
- Migration `AddEvidence`. 578 unit + 299 integration green; 0 warnings; format clean.
- Known: no JPEG magic-byte check; spelled-out contacts not caught; pending uploads not swept.
