# Brief — S4.3 My projects and PDF export

| | |
| --- | --- |
| Branch | `feature/s4.3-my-projects-pdf` |
| Milestone | M4 — Portfolio and progress |
| Depends on | S4.2 (merged) |
| Relevant decisions | [D-029](../../decisions/D-029-skill-levels-and-badges.md), [D-028](../../decisions/D-028-evidence-uploads.md) |
| Design screen | 8 — My projects (`docs/design/screens/08-my-projects.html`); screen 3 "See my portfolio" link (folded from S4.1) |
| Approved dependency | `QuestPDF` (NuGet, latest stable 2026.9.x; Community licence: free under US$1M annual revenue — Ntsika approved 2026-12-15). No other new package. |

**User story:** As a child, I see all my projects with photos of my work, my pillar levels and badges in one place, and download them as a PDF. As a parent, I can download my child's portfolio PDF too.

## Acceptance criteria
- **Child `/portfolio` (screen 8)**, link "My projects" in the child nav (it may exist already; make it work) and "See my portfolio" under the "My four pillars" card on Home:
  - Header "My projects" + **Export portfolio (PDF)** button (downloads a file).
  - "My skill trees": the four pillars with levels (reuse S4.2's `PillarLevels`/data).
  - "Badges": all badges (reuse S4.2 `BadgeRow` or a grid variant).
  - Project cards, newest activity first: cover = a photo of the work (latest Ready photo; a neutral placeholder if none), title, status line ("In progress · 4 of 6 missions" / "Finished"), a per-pillar row showing which of Create/Discover/Engineer/Build/Show have evidence (pillar-coloured marks, text not colour-only), the **Quest stamp** mark when that project earned it. In-progress card links to `/missions/{assignmentId}`.
  - Empty state: "No projects yet. Start one from Home." with a link.
- **Done when:** a finished Quest appears with evidence from all four pillars and a stamp; the PDF downloads.
- **PDF** (`GET /me/portfolio.pdf` for the child; `GET /parent/children/{childId}/portfolio.pdf` for the parent, link on each child tile in "My children"):
  - Page 1: "<Child display name>'s portfolio", date made, the four pillar levels, badges.
  - Then one section per project (approved assignments only; newest first): title, status, then each mission in order: pillar, mission title, reflection (if any), up to 3 photos (embedded, scaled down), voice notes listed as "Voice note" (no audio in PDF). Show the Quest stamp on finished projects.
  - AI-generated text and child text rendered as plain text. Child first name only (display name) — no surname, no family email, no ids.
  - Bounded work: at most 20 projects and 60 photos per PDF (newest first; note when trimmed: "Older projects are not included."). Photos downloaded from Blob server-side through `IEvidenceStorage` (add a read/download method), downscaled if needed so the PDF stays small (target < 10 MB). Filename `portfolio-<displayname-slug>-<yyyy-MM-dd>.pdf`, `Content-Disposition: attachment`, `Cache-Control: no-store`.
  - Generation is synchronous in the request (no background job) but must not block threads (async downloads; QuestPDF generation is CPU-bound — fine at this size).
- Tenancy: child gets only their own; parent only children of their family (404 `child_not_found` otherwise); child session refused on parent routes, as in S4.2.

## Backend part
- **Portfolio** module owns it. Reuse `ProgressService` (levels + badges) and `IMissionHistory`. You will need **all** assignments of a child, not only finished missions: extend `IMissionHistory` (or add a small Missions public read method) to return the child's assignments (approved/active/completed) with mission list in order (key, pillar, title), done keys, status, CreatedAt/CompletedAt, quest title. One query + one `IQuestMissions` per distinct Quest, no N+1 per mission.
- `GET /me/portfolio` (child) and `GET /parent/children/{childId}/portfolio` (adult) → `PortfolioView { childName, pillars: PillarProgress[4], badges: BadgeView[], projects: [{ assignmentId, questTitle, status: InProgress|Finished, missionsDone, missionsTotal, pillarsWithEvidence: Pillar[] (incl. Show), hasStamp, cover: { evidenceId, url (read SAS 5 min) } | null, lastActivityAt }] }`. The parent JSON route is only needed if the frontend uses it; if not, skip it and say so.
- PDF: a `PortfolioPdf` document class (QuestPDF fluent API) fed by a plain data model (so layout is unit-testable without a DB: generate bytes, assert it starts with `%PDF` and page count > 0). `QuestPDF.Settings.License = LicenseType.Community` set once at startup. Use QuestPDF's bundled default font (no font files unless trivial; explain). Design tokens loosely (pillar colours as accents); printing on white is fine (dark background would waste ink) — explain.
- **Container check:** the API image is `mcr.microsoft.com/dotnet/aspnet:10.0` (backend/Dockerfile). Find out from the QuestPDF docs/package whether its native library needs extra Linux packages in that image (e.g. fontconfig/libfreetype). If it does, add the minimal `apt-get install` to the runtime stage. Verify as far as the sandbox allows (the sandbox cannot `docker build` the backend because of NuGet TLS; you can `dotnet publish` and run the output inside `mcr.microsoft.com/dotnet/aspnet:10.0` with a volume mount to prove the PDF renders there). Say exactly what was verified.
- Logging: ids only; never SAS URLs, never child names.

## Frontend part
- Regenerate the client. Route `app/(child-app)/portfolio/page.tsx` (or wherever child pages live — follow S3.1's layout and kid-mode rules), thin. Components under `features/portfolio/` (e.g. `projects/`). Reuse S4.2 progress components.
- Export button: a plain `<a href="/api/me/portfolio.pdf" download>` styled as the pill button (same-origin cookie via the Next rewrite) — no JS blob handling unless needed; explain. Parent: same on "My children" tiles.
- Cover images: `<img>` with alt "Photo of your work on <title>" (no next/image optimisation of SAS URLs). 44 px targets, tokens only, child copy, loading/empty/error states.

## Tests
- Unit: PDF document renders (bytes start with `%PDF`), trims at limits, handles a project with no photos and a voice-note-only mission; portfolio view mapping (status, pillarsWithEvidence, cover choice, stamp).
- Integration (Postgres + Azurite): `/me/portfolio` empty and with a finished Quest (all pillars + Show with evidence, `hasStamp` true, cover url downloads); PDF endpoint returns `application/pdf`, attachment filename, non-empty `%PDF`; parent PDF for own child 200 and other family 404; child refused on parent route; sibling isolation.
- Vitest: view helpers (status line text, pillar marks).
- e2e: child finishes a whole Quest → `/portfolio` shows the project card with the stamp and four pillar marks → click Export → a download event with a `.pdf` filename. Home "See my portfolio" link works. Keep all specs green.

## Out of scope
Parent rating (S4.4), sharing links to the portfolio, editing/hiding projects, audio inside PDF, background PDF jobs or caching, custom fonts beyond what's trivial, skill "trees" beyond the four levels.
