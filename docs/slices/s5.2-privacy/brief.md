# Brief — S5.2 Privacy: export and delete my family

| | |
| --- | --- |
| Branch | `feature/s5.2-privacy` |
| Milestone | M5 — Harden and launch the pilot |
| Depends on | S5.1 (merged, PR #33) |
| Relevant decisions | [D-031](../../decisions/D-031-family-export-and-delete.md) (this slice), [D-003](../../decisions/D-003-authentication.md) (auth, child session), [D-025](../../decisions/D-025-quest-library-sharing.md) (library), [D-028](../../decisions/D-028-evidence-uploads.md) (evidence blobs), [D-030](../../decisions/D-030-usage-and-limits.md) (usage events, rate limits, worker rule) |
| Design screen | none (parent settings follows the parent-area layout and tokens) |
| Dependencies | None expected: ZIP via `System.IO.Compression` (in the framework). Ask before adding any package. |
| Privacy notice text | **Not in this slice** (Ntsika, 2026-12-18). `/privacy` keeps today's placeholder wording but renders from one content file so Ntsika's text drops in later with a consent-version bump. |

**User story:** As a parent, I can download everything NextGen Minds holds about my family, and delete my family's account
and all its data, so that I stay in control of my children's data (POPIA).

## Acceptance criteria
- **Export:** a signed-in adult (not in kid mode) downloads one ZIP, `nextgen-minds-family-<yyyy-MM-dd>.zip`, holding:
  - `family.json`: the adult (display name, email, consent given at + version, created), each child (display name, avatar,
    age band, created), and per child: Quest requests (interests, "something I noticed" text, sessions, minutes, status,
    dates), Quests (status, dates, the Quest content as JSON), assignments and mission progress, reflections, mission
    confirmations, evidence metadata (kind, content type, mission, created, file path inside the ZIP), plus the family's
    ratings (stars, comment, dates). Stable property names, camelCase, a `exportVersion: 1` and `exportedAt`.
  - `evidence/<child>/<project>/<mission>-<n>.<ext>`: every **Ready** evidence file (safe, readable names; no blob names or
    SAS URLs anywhere in the ZIP).
  - Never: PIN hash, PIN lock state, password hash, security stamps, other families' data, AI call logs, usage events.
- The ZIP is **streamed** (blob → zip entry → response) so a family with many photos never sits whole in memory. A missing
  blob is skipped and listed in `family.json` under `missingFiles` rather than failing the export.
- Export is rate limited per IP with a new policy (config, e.g. 3 per 10 minutes) and returns 429 `too_many_requests` like
  S5.1.
- **Delete:** `POST` with the adult's password and the word `DELETE`. Wrong password → 400 with a field code; wrong word →
  400 with a field code; both are rate limited like sign-in (reuse `RateLimitPolicies.SignIn`). Not allowed in kid mode
  (`NoKidMode`) or from a child session.
- Delete removes exactly what D-031 lists, across all five modules, then signs the adult out and clears the child-session
  and kid-mode cookies. Response 204. After it: sign-in with the old email fails; old child and kid-mode cookies are
  refused (401/403, not 500); a new sign-up with the same email works.
- **Order:** delete every blob under `{familyId}/` first (idempotent), then all rows in **one** database transaction. A
  failure leaves a retryable state and returns a ProblemDetails, never a half-deleted family that can't be deleted again.
- A Quest generation job already running for the family must not recreate rows or crash the worker after the delete
  (it finds its request gone, logs ids only and moves on).
- Kept: `insights.AiCallLogs` rows only. Other families' library copies and their ratings still work; the deleted original
  is no longer offered by the library.
- Logs and telemetry: ids and counts only (`"Family {FamilyId} deleted: {RowCount} rows, {BlobCount} files"`), never
  names, emails, text or file names. A `FamilyDeleted` usage event is **not** stored (it would carry the family id we just
  removed); emit a structured log line only.
- **Frontend:** `/parent/settings`, linked from the parent area nav, with two sections:
  - "Download your family's data": one button; shows progress while downloading; friendly messages for 429 and errors (no
    raw JSON). Reuse the S5.1 PDF approach (fetch → blob → save) or a plain link; pick the simplest that never shows raw
    JSON and explain the memory trade-off for large ZIPs.
  - "Delete your family": explains what is deleted and what is kept (D-031, plain words), password field, a field where
    they type DELETE, a destructive button. After success → a public goodbye page (`/goodbye`) saying everything is gone.
- **`/privacy`**: renders from one content file (e.g. `features/privacy/privacyNotice.ts`, sections of headings and
  paragraphs rendered as text, no markdown library, no `dangerouslySetInnerHTML`). Keep today's placeholder wording and
  version `2026-12-draft`; add factual sections: how to download your data, how to delete it, what is kept after delete
  (anonymous AI cost records; telemetry with ids only for up to 30 days; database backups for up to 7 days). No legal
  claims. Copy for parents, plain words.
- Accessibility: real buttons, labels, 44 px targets; the destructive button looks destructive (warning token) and is
  disabled until both fields are filled.

## Backend part
- Each module exposes one small public contributor, e.g. `IFamilyDataContributor` with `ExportAsync(familyId, writer, ct)`
  and `DeleteAsync(familyId, ct)` (or two interfaces if that reads better; explain). Families, Quests, Missions,
  Portfolio (incl. blobs via `IEvidenceStorage`, add `DeleteByPrefixAsync` or equivalent) and Insights (usage events)
  each implement it; all registered in DI. A coordinating service (Families module) runs them in a fixed order inside one
  transaction. No module queries another module's tables.
- Endpoints in the Families module: `GET /families/me/export` (application/zip) and `POST /families/me/delete`. Thin:
  bind → service → map `Result` to HTTP. Tenancy: the family id comes from the signed-in adult only.
- Tenant filter: deletes may need `IgnoreQueryFilters()` scoped to `FamilyId == familyId`; every such query names the
  family id explicitly (same care as `QuestLibrary`).
- OpenAPI updated; regenerate the client.

## Contract
- `GET /api/families/me/export` → 200 `application/zip` (Content-Disposition attachment with the file name); 401/403;
  429 `too_many_requests` + Retry-After.
- `POST /api/families/me/delete` body `{ "password": string, "confirmation": string }` → 204; 400 ProblemDetails with
  `fieldCodes` (D-022), e.g. `password: password_incorrect`, `confirmation: confirmation_mismatch`; 401/403; 429.

## Frontend part
- `features/families/` (or a new `features/privacy/`, explain): settings page components, `useDeleteFamily` mutation,
  export download helper, privacy content file and renderer.
- Routes: `(parent)/parent/settings/page.tsx`, `(public)/goodbye/page.tsx`, `(public)/privacy/page.tsx` (renders the
  content file). Nav link "Settings" in the parent area. Loading, empty and error states.

## Tests
- Unit: each contributor's export mapping (no PIN hash, no blob names); ZIP entry naming; confirmation validation.
- Integration (Testcontainers + Azurite or the existing storage fake): two families, each with children, requests (one with
  noticed text), Quests (one approved library original copied by the other family, rated by both), assignments, evidence
  files, reflections, confirmations, usage events, AI call logs. Export family A → contains all of A's data and nothing of B.
  Delete family A → every A row and blob gone; B intact incl. its copy of A's Quest and its rating; library no longer offers
  A's original; AiCallLogs still there; old cookies refused; same email can sign up again. Wrong password / wrong word →
  400 with codes, nothing deleted. Delete while a generation job for A is mid-flight → no crash, no rows recreated.
  Retry after a simulated failure between blobs and rows completes.
- Playwright: parent downloads the export (file received, is a ZIP); parent deletes the family → goodbye page → old
  sign-in fails. Update the M1 smoke only if a nav change breaks it.
- Domain rules touched: 5 (children never hold credentials — child cookies die with the family), 6 (minimal child data —
  the export shows exactly what we hold).

## Out of scope
- The real privacy notice text and a consent-version bump (Ntsika; drop in later).
- Deleting one child only; editing account details; changing password; email confirmation of deletion.
- Purging Application Insights or backups early; a deletion grace period (D-031: immediate).
- Admin tools to delete on someone's behalf.
