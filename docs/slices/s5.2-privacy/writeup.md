# S5.2 — Privacy: export and delete my family

| | |
| --- | --- |
| Milestone | M5 |
| Branch / PR | `feature/s5.2-privacy` / PR link in [run-log.md](run-log.md) |
| User story | As a parent, I can download everything NextGen Minds holds about my family, and delete my family's account and all its data, so that I stay in control of my children's data (POPIA). |
| Relevant decisions | [D-031](../../decisions/D-031-family-export-and-delete.md), [D-032](../../decisions/D-032-adult-session-recheck.md), [D-003](../../decisions/D-003-authentication.md), [D-025](../../decisions/D-025-quest-library-sharing.md), [D-028](../../decisions/D-028-evidence-uploads.md), [D-030](../../decisions/D-030-usage-and-limits.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S5.1 |

> **Status when this was written:** QA loop 1 failed on one backend defect, which is now fixed and covered by tests. QA loop 2 was stopped part-way (Ntsika, 2026-12-20) and continues in a cloud session on the pushed branch. The Reviewer has not run yet. Read this with that in mind.

## What was built

- **What a parent can now do**
  - **Settings page** (`/parent/settings`, "Settings" in the parent nav):
    - Download the family's data as one ZIP.
    - Delete the family. This needs the password plus the word `DELETE` typed exactly (case-sensitive after trim).
  - **Goodbye page:** after a delete, the parent lands on the public `/goodbye` page.
  - **Privacy page:** `/privacy` now says how to download, how to delete, and what is kept afterwards.
- **Backend**
  - **Endpoints** (Families module):
    - `GET /families/me/export` streams `nextgen-minds-family-<yyyy-MM-dd>.zip`.
    - `POST /families/me/delete {password, confirmation}` returns 204.
      - Wrong password or word: 400 with `fieldCodes`.
      - Locked account: 423 `locked_out`.
      - Rate limited: 429.
  - **How the modules take part:** three small interfaces in `Shared/Privacy`, coordinated by `FamilyPrivacyService`.
    - `IFamilyDataExporter`.
    - `IFamilyDataEraser`, which carries an `Order`.
    - `IFamilyFileEraser`, used by Portfolio only.
    - Each module (Families, Quests, Missions, Portfolio, Insights) implements the ones it needs in its own `Privacy/` folder.
  - **Storage:** `IEvidenceStorage` gained `OpenReadAsync` and `DeleteByPrefixAsync`.
  - **Rate limit:** new policy `FamilyExports`, 3 per 600 s per IP. Delete reuses the `SignIn` limit.
  - **Recheck setting:** new `Auth:SecurityStampValidationInterval`, 1 minute by default (D-032).
  - **Guard against a deleted family's old browser:** `FamilyMustExistInterceptor`, an EF `SaveChangesInterceptor`.
    - It refuses any save that adds a tenant-owned row for a family that no longer exists.
    - The refusal is answered as 401 `family_gone` by `FamilyNoLongerExistsHandler`.
  - **Worker:** `QuestRequestProcessor` survives a family deleted mid-job.
- **Frontend**
  - The `features/privacy/` folder holds:
    - The settings, download and delete components.
    - The `useDeleteFamily` and `useExportDownload` hooks.
    - `fetchExport` and `saveFile`.
    - The error mapping in `deleteFamily.ts` and `exportDownload.ts`.
    - The privacy content file `privacyNotice.ts` and `PrivacyNoticeView`.
  - `TextField` gained `hint` and `autoCapitalize`.
  - The typed client was regenerated.
- **Tests**
  - **Unit:**
    - Export collector.
    - ZIP writer on a forward-only stream.
    - Evidence path naming, the file name and the confirmation word.
    - A reflection guard: exported types hold no PIN hash, lock state, blob name or family ids.
  - **Integration (PostgreSQL + Azurite):** export A holds all of A and nothing of B. Delete A then:
    - Removes every A row and blob.
    - Leaves B intact, including B's copy of A's Quest and B's rating.
    - Keeps the AI call logs.
    - Stops the library offering A's original.
    - Refuses old cookies.
    - Lets the same email sign up again.
  - **Integration, failure and edge cases:**
    - Wrong password or word deletes nothing; lockout gives 423.
    - A failure between blobs and rows can be retried.
    - Delete during a generation job leaves no rows.
    - The D-032 copied-cookie tests.
    - A stale child or adult browser inside the one-minute window: quest request, add child, evidence link, upload confirm and a mid-generation save all create nothing.
  - **Vitest:** delete field-code mapping, export error and 429 wording, and the delete form's enabled state.
  - **Playwright** (`e2e/s5.2-privacy.spec.ts`):
    - The public pages.
    - Download → delete → goodbye. The ZIP is parsed and the JPEG checked; Back and the old sign-in both fail.
    - The 429 message.

## Why

M5 hardens the pilot before launch. A parent must be able to see and remove everything we hold about their children (POPIA). That is the counterpart of domain rule 6 (minimal child data).

Rule 5 applies too: children never hold credentials, so child sessions must die with the family.

D-031 records Ntsika's choices:
- Delete is immediate, with a password and the word DELETE.
- Library originals go too.
- Only anonymous AI cost rows are kept.

## How it works

### Data flow

**Export**
1. The browser fetches `/api/families/me/export`. The family id comes only from the signed-in adult; kid mode and child sessions get 403.
2. `FamilyPrivacyService` asks each module's `IFamilyDataExporter` for its part. `FamilyExportCollector` builds `family.json` from those parts.
3. `ZipFamilyExportWriter` writes `family.json`, then copies each Ready evidence blob (`OpenReadAsync`) into `evidence/<child>/<project>/<mission>-<n>.<ext>` and on to the response. Nothing is buffered whole.
4. A missing blob is skipped and listed under `missingFiles`.
5. The browser turns the response into a Blob and saves it through a temporary link.

**Delete**
1. The endpoint binds `{password, confirmation}`. The service checks the password with the same lockout as sign-in, and checks the word.
2. It deletes every blob under `{familyId}/` first (`DeleteByPrefixAsync`, idempotent).
3. It runs each `IFamilyDataEraser` in `FamilyDataOrder` inside one transaction.
4. It signs the adult out, clears the child and kid-mode cookies, and logs ids and counts only.
5. The frontend clears every TanStack Query cache and goes to `/goodbye`.

**After the delete**
- Another device still holds a valid cookie for up to about a minute, until the security stamp recheck (D-032).
- In that minute, reads find nothing, and any write that would add a tenant row is refused by `FamilyMustExistInterceptor` with 401 `family_gone`.

### Key files

| File | Role |
| --- | --- |
| `backend/src/NextGenMinds.Api/Modules/Families/Privacy/FamilyPrivacyService.cs` | Coordinates export and delete across modules |
| `backend/src/NextGenMinds.Api/Modules/Families/Privacy/FamilyPrivacyEndpoints.cs` | The two thin endpoints |
| `backend/src/NextGenMinds.Api/Modules/Families/Privacy/ZipFamilyExportWriter.cs` | Streams the ZIP |
| `backend/src/NextGenMinds.Api/Shared/Privacy/*.cs` | The contributor interfaces and the delete order |
| `backend/src/NextGenMinds.Api/Modules/*/Privacy/*DataContributor.cs` | Each module's export and delete of its own tables |
| `backend/src/NextGenMinds.Api/Modules/Families/Persistence/FamilyMustExistInterceptor.cs` | Refuses new rows for a deleted family |
| `backend/src/NextGenMinds.Api/Modules/Families/Auth/AuthOptions.cs` | The one-minute session recheck (D-032) |
| `frontend/features/privacy/components/SettingsView.tsx` | The settings page (download and delete sections) |
| `frontend/features/privacy/deleteFamily.ts`, `exportDownload.ts` | Map API answers to plain messages |
| `frontend/features/privacy/privacyNotice.ts` | The privacy notice content (placeholder, `2026-12-draft`) |

### Domain and safety rules enforced

- **Rule 5, children never hold credentials:** child and kid-mode cookies are cleared on delete and refused afterwards, with 401 or 403, never 500. `FamilyPrivacyTests` covers this.
- **Rule 6, minimal child data:** the export shows exactly what we hold. The reflection test guards against internal fields leaking.
- **Tenancy:**
  - Every `IgnoreQueryFilters` in the delete names `FamilyId == familyId`. The `TenantFilterBypassTests` allow-list was extended.
  - The integration tests prove family B is untouched.
- **Logging:** ids and counts only. No usage event is stored for the delete.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Three role interfaces per module | One `IFamilyDataContributor` | Only Portfolio deletes files; the delete needs an order | Slightly more types |
| Stream the ZIP with `AllowSynchronousIO` for this response only | Buffer to a temporary file | `ZipArchive` writes small synchronous chunks; streaming keeps server memory flat (QA: 36 MB, 181 → 197 MB working set) | 27 s for 36 MB against Azurite; recheck on real Blob Storage |
| Browser fetch → Blob → save | Plain `<a download>` | A 429 or other error stays a friendly message on Settings | The whole ZIP sits in browser memory; revisit if families get large |
| Blobs first, then rows in one transaction | Rows first | A failure leaves a state that can be deleted again | Files can be gone while rows remain, until the retry |
| Recheck the sign-in every minute (D-032) | Keep the 30 minutes from S1.1 | A copied cookie dies quickly after delete or sign-out | One user lookup per minute per active session |
| Guard new rows in an EF save interceptor | A lookup on every request; an in-memory tombstone; FKs to `Families` everywhere | One primary-key lookup only on saves that add tenant rows; works across replicas; no schema change | A delete that commits in the milliseconds between the check and the insert can still leave one orphan row; closing that needs FKs to `Families` (a decision and a migration) |
| Confirmation word exact (`DELETE`) | Case-insensitive | Ntsika's call; the field auto-capitalises | A parent who types lowercase sees a field message |
| Export 429 reads `Retry-After` | A fixed message | The server knows the real wait | None |

## Known limitations and follow-ups

- **Out of scope:**
  - The real privacy notice text and the consent-version bump (Ntsika).
  - Deleting one child only.
  - Account edits.
  - A grace period.
  - Purging telemetry or backups early.
- **Process gaps at write-up time:** QA loop 2 is unfinished (continuing in the cloud), and the Reviewer has not run. Both should finish before merge.
- **Delete race:** a millisecond race can leave one orphan row (see Trade-offs). Suggested follow-up: FKs from tenant tables to `Families`.
- **Rate limit order:** the export rate limit runs before authorisation, so anonymous calls also use up an IP's permits.
- **Windows tooling:**
  - `npm run api:generate` fails on Windows (`${OPENAPI_URL:-…}` shell syntax). Suggested: a small `fix/` branch.
  - Playwright locally needs `PW_CHROMIUM_PATH` when the pinned Chromium is not installed.

## How to try it

1. `docker compose up -d`, then `dotnet run --project backend/src/NextGenMinds.Api` and `cd frontend && npm run dev`.
2. Sign up, add a child, run a Quest and add a photo to a mission.
3. Open **Settings**, choose **Download your family's data**, and open the ZIP. Check `family.json` and the `evidence/` folder.
4. In **Delete your family**, enter the password, type `DELETE` and press the delete button. You land on `/goodbye`, and signing in with the old email now fails.
5. `npx playwright test e2e/s5.2-privacy.spec.ts` runs the same flow.
