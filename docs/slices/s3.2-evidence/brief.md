# Brief — S3.2 Child adds evidence

| | |
| --- | --- |
| Branch | `feature/s3.2-evidence` |
| Milestone | M3 — Doing the missions |
| Depends on | S3.1 (merged) |
| Relevant decisions | [D-028](../../decisions/D-028-evidence-uploads.md), [D-023](../../decisions/D-023-quest-storage.md), [D-019](../../decisions/D-019-staging-migrations.md) |
| Design screen | 7 — Mission player, "Show what you made" panel: **Add a photo**, **Voice note**, "What surprised you?" |
| Approved dependency | `Azure.Storage.Blobs` (NuGet). No other new package. |

**User story:** As a child, on each mission I add a photo of my work or a short voice note, and write what surprised me, so my project has real evidence from every pillar.

## Acceptance criteria
- **Photo:** **Add a photo** opens the camera or gallery (`<input type="file" accept="image/*" capture="environment">`). The browser resizes to ≤ 1600 px on the long side and re-encodes as JPEG (quality ~0.8), which also drops EXIF/location, then uploads straight to Blob. A thumbnail appears; **Remove** deletes it. Button hint: "Photo of your work, not you."
- **Voice note:** **Voice note** records with `MediaRecorder` (whatever audio type the browser supports: webm/opus, mp4/aac, ogg), stops at 60 s, can be played back, kept or removed. Hidden when recording isn't supported.
- **Reflection:** "What surprised you?" text, ≤ 280 characters, saved per mission (editable). Screened like "something I noticed": blocked terms refused, **and** digits, email addresses and links refused (a child must not type phone numbers or addresses) — friendly message.
- **Finish mission** needs at least one confirmed photo or voice note on that mission → otherwise 409 `evidence_required` and the button shows "Add a photo or voice note first." (Reflection optional.) Already-finished missions are unaffected.
- Limits: photo ≤ 2 MB JPEG; voice ≤ 3 MB; ≤ 3 photos and ≤ 2 voice notes per mission (409 `evidence_limit`). Evidence can only be added to the **current** (Now) mission or a Done one of an Active assignment; never to another child's.
- Uploads **never pass through the API**. An expired or wrong SAS is refused by storage. An upload that turns out oversize or the wrong type is deleted and the evidence is refused on confirm.
- Works over slow mobile data: progress/pending state, retry on failure, no double uploads on double tap.

## Backend part
- **Module:** evidence belongs to **Portfolio** (`Modules/Portfolio/`, `portfolio` schema), per CLAUDE.md. Avoid a dependency cycle between Missions and Portfolio: Portfolio may call a Missions public interface (e.g. "is this mission open for evidence for this child?"); for the Finish rule, Missions owns a small abstraction (e.g. `IMissionFinishRule` / `IMissionEvidence`) that Portfolio implements (dependency inversion). Explain the shape chosen.
- `portfolio.Evidence`: Id, FamilyId (ITenantOwned), ChildId, AssignmentId, MissionKey (text), Kind (Photo|Audio), ContentType, SizeBytes, BlobName, Status (Pending|Ready), CreatedAt, ConfirmedAt. `portfolio.Reflections`: (AssignmentId, MissionKey) unique, Text, UpdatedAt. One migration.
- `IEvidenceStorage` (Shared or Portfolio): create upload SAS, create read SAS, get properties, delete. Implementation with `Azure.Storage.Blobs` from a connection string (`ConnectionStrings:Blob`); options with `ValidateOnStart`; container `evidence` created if missing (local/dev), private access. Use `IHttpClientFactory`/SDK defaults appropriately; a fake for unit tests if useful.
- Endpoints (Child policy; explain names):
  - `POST /evidence/upload-url` `{ assignmentId, missionKey, kind, contentType, sizeBytes }` → 201 `{ evidenceId, uploadUrl, expiresAt, headers: { "x-ms-blob-type": "BlockBlob", "Content-Type": … } }` | 400 (type/size) | 404 | 409 `evidence_limit` / `mission_not_open`.
  - `POST /evidence/{id}/confirm` → 200 evidence item | 400 `upload_invalid` (missing, oversize, wrong type → blob deleted) | 404.
  - `GET /assignments/{id}/missions/{key}/evidence` (or extend the assignment view — choose) → items `{ evidenceId, kind, contentType, url (read SAS, 5 min), createdAt }` + reflection text.
  - `DELETE /evidence/{id}` → 204 (deletes blob + row; only on an unfinished mission? — allow on any mission of an Active assignment, but Finish rule stays satisfied only if one remains for unfinished; for done missions deleting the last item is refused 409 `evidence_required` — explain).
  - `PUT /assignments/{id}/missions/{key}/reflection` `{ text }` → 204 | 400 with fieldCodes.
  - Finish: 409 `evidence_required` when no Ready evidence.
- Pending uploads never confirmed are ignored in counts after 15 minutes (no sweeper yet — note as follow-up).
- Logging: ids only, never blob URLs/SAS.
- **Infra (Bicep):** `evidence` blob container (private); blob CORS allowing the web app's origin for `PUT, GET, HEAD, OPTIONS` with headers `content-type, x-ms-blob-type, x-ms-version`; a Container App secret from `storage.listKeys()` as a connection string → `ConnectionStrings__Blob` on the API. No role assignments (deploy identity is Contributor). Keep `allowBlobPublicAccess: false`.
- **Local:** Azurite from docker-compose; dev connection string in `appsettings.Development.json` (Azurite's well-known dev key is public and fine to commit); set Azurite blob CORS at startup in Development if needed for the browser.
- **Tests:** Azurite in integration tests via a generic Testcontainers container (`mcr.microsoft.com/azure-storage/azurite`) — **no** `Testcontainers.Azurite` package. CI e2e job gains an Azurite service.

## Frontend part
- Regenerate the client. Evidence lives under `features/portfolio/` (mirrors the backend module) and plugs into the mission player's side panel.
- Photo: resize/re-encode with canvas (`createImageBitmap` where available), upload with `fetch(uploadUrl, { method: "PUT", headers, body })`, confirm, then refetch. Voice: `useVoiceRecorder` hook (MediaRecorder; 60 s cap; cleanup tracks on unmount). Reflection: save with debounce or explicit **Save**; show field errors.
- Finish disabled with the hint until there is evidence; server 409 `evidence_required` handled the same way.
- 44 px targets, tokens only, child copy, pending/progress/error/retry states; no `useEffect` for data fetching.

## Tests
- Integration (Postgres + Azurite): upload-url → PUT to SAS → confirm → listed with working read URL; expired SAS refused by storage; oversize/wrong type deleted on confirm; per-mission limits; mission not open / another child / another family 404; Finish 409 without evidence and 204 with; delete; reflection screening (blocked term, digits, email, link) and save; logs contain no SAS.
- Unit: limits/validation, reflection screen.
- Vitest: resize helper (size/type maths), recorder hook basics, evidence view helpers.
- e2e: add a photo (fixture file via `setInputFiles`), see thumbnail, write a reflection, finish; Finish blocked before evidence. Voice via Chromium fake media flags if cheap; otherwise unit-level only. Keep existing specs green (S3.1 flows must now add a photo before each Finish — add a helper).

## Out of scope
Parent view of evidence and portfolio (M4), AI checks on photos, video, evidence deletion requests/retention (S5.2), pending-upload sweeper, offline queueing.
