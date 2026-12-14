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

## 2026-12-14 — frontend handoff (done)
- `features/portfolio/` evidence panel in the player: Add a photo (canvas resize ≤ 1600 px JPEG 0.8, retry 1200/0.6 if > 2 MB; upload-url → PUT with returned headers, `credentials: "omit"` → confirm), thumbnails + Remove; Voice note (`useVoiceRecorder`, 60 s cap, playback, Keep/Remove; hidden when unsupported); reflection with explicit Save and friendly fieldCode messages.
- Finish disabled until evidence; 409 `evidence_required` handled. Staged progress; double-upload guard; failed upload deletes its pending item; read URLs never cached (refetch every 4 min / on media error).
- e2e: `addPhoto` helper + `e2e/fixtures/work.jpg`; S3.1 specs add a photo before Finish; new `s3.2-evidence.spec.ts` (blocked Finish, add/remove/re-add, ≤ 1600 px JPEG stored, fake-mic voice note, reflection error then save, finish).
- Lint, typecheck, format, build clean; Vitest 157; e2e 9/9.

## 2026-12-14 — QA (PASS)
- All criteria pass; no defects. Added `EvidenceHardeningTests` (read SAS can't write or read other blobs, id-only blob names, concurrent confirm, reflection tenancy, one-byte-over limits). Fresh-Azurite e2e run passes (API creates container + CORS).
- 578 unit + 306 integration; Vitest 157; e2e 9/9. Watch: CI Azurite runs without `--skipApiVersionCheck` (fine on 3.38.0).

## 2026-12-14 — review (APPROVE, minors taken)
- Reviewer: APPROVE, no blockers. Taking: create-only upload SAS (no overwrite after confirm) + test + D-028 wording; confirm re-checks the mission is open and uses a conditional update; blocked-term screen moved out of Quests' concrete class; pin Azurite 3.38.0 in CI and tests; SAS issued after save. Frontend: refetch-on-error once per result; recorder stops tracks if MediaRecorder throws or on early unmount; don't delete evidence when only the confirm response was lost; one `fieldCode` helper; replace `waitForTimeout` in the voice spec.
- Left as follow-ups: confirm/delete/finish races without a lock (same stance as the daily limit); pending-upload sweeper.

## 2026-12-14 — minors done, write-up
- Backend: create-only upload SAS (Azurite verified; `Put_AfterConfirm_IsRefusedByStorage`), confirm re-checks the mission and uses conditional update/delete, `Shared/Safety/BlockedTermScreen`, Azurite pinned 3.38.0, SAS after save. 578 unit + 309 integration.
- Frontend: refetch-on-error capped per result, recorder cleanup on throw/early unmount, no delete when only the confirm answer is lost, shared `fieldCode()`, condition wait in the voice spec. Vitest 171; e2e 9/9.
- Write-up added.
