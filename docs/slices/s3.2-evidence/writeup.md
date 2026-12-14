# S3.2 — Child adds evidence

| | |
| --- | --- |
| Milestone | M3 — Doing the missions |
| Branch / PR | `feature/s3.2-evidence` / #28 |
| User story | As a child, on each mission I add a photo of my work or a short voice note, and write what surprised me, so my project has real evidence from every pillar. |
| Relevant decisions | [D-028](../../decisions/D-028-evidence-uploads.md) (new), [D-022](../../decisions/D-022-field-error-codes.md), [D-019](../../decisions/D-019-staging-migrations.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S3.1 |
| New dependency | `Azure.Storage.Blobs` 12.30.2 (approved on the M3 plan card) |

## What was built

- **User-visible:** the mission player's "Show what you made" panel (design screen 7):
  - **Add a photo** opens the camera or gallery ("Photo of your work, not you."). The photo is resized in the browser, then shown as a thumbnail with **Remove**.
  - **Voice note** records up to 60 s, with playback, **Keep** and **Remove**. It is hidden where recording isn't supported.
  - **What surprised you?** takes up to 280 characters and has a **Save** button. Numbers, emails, links and blocked words get a friendly message.
  - **Finish mission** stays disabled until the mission has a photo or a voice note ("Add a photo or voice note first.").
- **Backend:**
  - New **Portfolio** module (`portfolio` schema):
    - `StoredEvidence` (Pending → Ready) and `Reflection`;
    - `IEvidenceStorage` on `Azure.Storage.Blobs`;
    - `EvidenceService`, `ReflectionService` and the validators;
    - endpoints `POST /evidence/upload-url`, `POST /evidence/{id}/confirm`, `GET /assignments/{id}/missions/{key}/evidence`, `DELETE /evidence/{id}` and `PUT /assignments/{id}/missions/{key}/reflection`.
  - Missions owns `IMissionEvidence`, the Finish rule, which Portfolio implements. Missions also exposes `IMissionLookup` to Portfolio. Finish now returns 409 `evidence_required` when a mission has no evidence.
  - Blocked-term screening moved to `Shared/Safety/BlockedTermScreen`, used by both Quest requests and reflections.
  - Migration `AddEvidence`.
- **Infra:**
  - A private `evidence` container.
  - Blob CORS that allows only the web app's origin.
  - The secret `blob-connection` from `listKeys()`, mapped to `ConnectionStrings__Blob`. No role assignments, and nothing for Ntsika to set up.
  - Azurite pinned to 3.38.0 in docker-compose, CI e2e and the tests.
- **Frontend:**
  - `features/portfolio/`:
    - `imageResize` (canvas, ≤ 1600 px JPEG 0.8, a retry at smaller settings if the file is still too big);
    - `uploadEvidence` (upload-url → PUT → confirm);
    - `useVoiceRecorder` (MediaRecorder);
    - the hooks for list, remove and save;
    - the `EvidencePanel`, `PhotoButton`, `VoiceNote`, `EvidenceList`, `ReflectionField` and `UploadStatus` components.
  - A shared `fieldCode()` helper.
- **Tests:**
  - Integration (Postgres + Azurite): about 60 cases.
    - **Uploads:** the full upload round trip; the SAS is create-only, lasts 5 minutes and covers one blob; storage refuses expired, retargeted or overwriting PUTs; a read SAS can't write or read another blob; blob names are ids only.
    - **Confirm:** an oversize or wrong-type upload is deleted on confirm; confirming after the project finished returns 409; confirm can race a delete without breaking; a concurrent confirm creates one item.
    - **Rules:** the limits and pending uploads; the Finish rule; the delete rules; the reflection screening; tenancy (another child or family gets 404); no SAS in the logs.
  - Unit tests for the validators and the rules, plus boundary tests (Missions never references Portfolio, and Portfolio reads no other module's tables).
  - Vitest: the resize maths, the recorder hook (including cleanup when the constructor throws or the component unmounts early), the upload delete rules, and the evidence helpers.
  - Playwright: `s3.2-evidence.spec.ts`:
    - Finish is blocked without evidence;
    - adding, removing and re-adding a photo;
    - the stored JPEG is ≤ 1600 px;
    - a voice note via Chromium's fake microphone;
    - a reflection error, then a save;
    - finishing the mission.
    
    The S3.1 specs now add a photo before each Finish.
  - Final counts: 578 unit, 309 integration, 171 Vitest, 9 e2e.

## Why

Domain rule 2 says a Quest is complete only with evidence from all four pillars. Without evidence, "Finish mission" was just a button. This slice makes the work visible, which is what M4's portfolio and parent view will show. It also has to work on a budget Android phone over mobile data, which drove the direct-to-storage design and the resize in the browser.

## How it works

### Data flow

```mermaid
sequenceDiagram
    participant C as Child (browser)
    participant API as Portfolio endpoints
    participant M as IMissionLookup (Missions)
    participant B as Blob storage
    participant DB as PostgreSQL
    C->>C: resize photo (≤1600 px JPEG, no EXIF)
    C->>API: POST /evidence/upload-url {assignmentId, missionKey, kind, contentType, sizeBytes}
    API->>M: is this mission open for this child?
    API->>DB: limits; INSERT Pending evidence
    API-->>C: uploadUrl (create-only SAS, 5 min, one blob) + headers
    C->>B: PUT bytes (no cookies)
    C->>API: POST /evidence/{id}/confirm
    API->>M: still open?
    API->>B: blob properties (real size + type)
    API->>DB: UPDATE … SET Ready WHERE Status = Pending
    API-->>C: item with read SAS (5 min)
    C->>API: POST /assignments/{id}/missions/{key}/complete
    API->>DB: IMissionEvidence: any Ready item? else 409 evidence_required
```

1. **Ask for a link.** The service checks with Missions that the mission belongs to this child and is the current one, or a Done one of an Active project. It applies the limits: 3 photos and 2 voice notes, with Pending uploads counted for 15 minutes. It saves a Pending row, then signs a SAS with the account key for exactly `{familyId}/{assignmentId}/{evidenceId}`. The SAS is create-only, so a checked file can't be overwritten later, and it lasts 5 minutes.
2. **Upload.** The browser PUTs the bytes straight to Blob with the returned headers and no credentials. The API never handles the file.
3. **Confirm.** The service checks again that the mission is still open, then reads the blob's real size and content type. A missing blob keeps the row so the child can retry. An oversize file, the wrong type, or a project that has meanwhile finished deletes both the blob and the row. A conditional update makes a double tap, or a race with a delete, safe.
4. **Show.** The list returns Ready items, each with a 5-minute read-only SAS. The frontend never caches these links: it refetches every 4 minutes, and on an image error at most once per result.
5. **Finish.** Missions asks its own `IMissionEvidence`, which Portfolio implements, whether the mission has a Ready item. Missions never references Portfolio, so the modules don't form a cycle.
6. **Reflection.** It is trimmed, capped at 280 characters, and screened by the shared blocked-term screen plus a "personal details" rule (digits, `@`, links), then upserted.

### Key files

| File | Role |
| --- | --- |
| `backend/src/NextGenMinds.Api/Modules/Portfolio/Evidence/EvidenceService.cs` | Upload links, confirm, list, delete |
| `backend/src/NextGenMinds.Api/Modules/Portfolio/Storage/AzureEvidenceStorage.cs` | SAS signing (create-only upload, read-only view), properties, delete, local CORS |
| `backend/src/NextGenMinds.Api/Modules/Portfolio/Evidence/ReflectionScreen.cs` | Reflection screening |
| `backend/src/NextGenMinds.Api/Modules/Missions/IMissionEvidence.cs` | The Finish rule, owned by Missions |
| `backend/src/NextGenMinds.Api/Shared/Safety/BlockedTermScreen.cs` | Shared blocked-term screen |
| `infra/main.bicep`, `infra/modules/apps.bicep` | Container, CORS, connection secret |
| `frontend/features/portfolio/api/uploadEvidence.ts` | Link → PUT → confirm, with safe cleanup |
| `frontend/features/portfolio/imageResize.ts` | Browser resize and re-encode |
| `frontend/features/portfolio/hooks/useVoiceRecorder.ts` | Recording with cleanup |

### Domain and safety rules enforced

- **Rule 2:** Finish needs evidence (409 `evidence_required`). The last item on a Done mission can't be deleted.
- **Rule 6, minimal child data:**
  - Photos are re-encoded, which drops EXIF and location data.
  - Blob names hold ids only.
  - Reflections refuse digits, emails and links.
  - The camera hint says "your work, not you", and the child can remove a photo.
  - Parents will see all evidence in M4.
- **Rule 5:** Child policy only. Another child or family gets 404.
- **Security:**
  - The storage account stays private.
  - SAS links are short-lived and scoped to one blob, and are never logged.
  - CORS is limited to the web origin.
  - The account key lives only in a Container App secret.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Direct-to-Blob SAS uploads | Upload through the API | Bytes never load the API, and it works on slow data | More moving parts (CORS, confirm step) |
| Account-key SAS | User-delegation SAS with managed identity | The deploy identity is Contributor and can't assign roles | Key rotation means redeploying; revisit for production |
| Create-only upload SAS | Create + write | A confirmed file can't be swapped afterwards | A retry needs a new link (already the case) |
| Confirm checks size and type properties | Read the bytes (magic numbers) | Cheap, with no download | A client could mislabel non-JPEG bytes as JPEG; add a magic-byte check if abused |
| Resize and re-encode in the browser | Resize on the server | Smaller uploads on mobile data, and EXIF is dropped before upload | Browser-dependent quality |
| No AI photo check | AI "no person" check | Cost and accuracy; parents review in M4 | Revisit if pilots show photos of children |
| Explicit Save for reflections | Autosave with debounce | No error flashes while a child is typing | One more tap |
| Limits without a lock | `SELECT … FOR UPDATE` | The UI sends one upload at a time (same stance as the daily limit) | Parallel confirms could go one over |

## Known limitations and follow-ups

- **No sweeper for abandoned uploads.** Pending rows and orphan blobs from uploads that were never confirmed are not cleaned up yet. They are ignored in counts after 15 minutes.
- **Races without a lock.** Confirm, delete and finish don't lock, so in rare parallel cases a mission could go one over the limit or lose its last item.
- **No magic-byte check** on uploaded files.
- **Spelled-out contact details** ("at gmail dot com") are not caught by the reflection screen.
- **Deletion requests and retention** are planned for S5.2.
- **No parent view** of the evidence yet; that is M4.
- **Real-device check pending.** The plan's done-when is a child uploading a photo on a budget Android phone over mobile data. Ntsika should try it on staging after merge.

## How to try it

1. Start Postgres and Azurite with `docker compose up -d`, then run the API and the web app.
2. Make a project, approve it, and start the missions.
3. On a mission, Finish stays disabled. Add a photo, and try a voice note. Write "What surprised you?" with a phone number to see the friendly message, then save a normal one.
4. Finish the mission. The next mission starts with an empty panel.
