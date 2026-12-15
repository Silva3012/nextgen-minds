# S4.3 — My projects and PDF export

| | |
| --- | --- |
| Milestone | M4 — Portfolio and progress |
| Branch / PR | `feature/s4.3-my-projects-pdf` / see PR |
| User story | As a child, I see all my projects with photos of my work, my pillar levels and badges in one place, and download them as a PDF. As a parent, I can download my child's portfolio PDF too. |
| Relevant decisions | [D-029](../../decisions/D-029-skill-levels-and-badges.md), [D-028](../../decisions/D-028-evidence-uploads.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S4.2. Also carries Home's "See my portfolio" link, from S4.1, which Ntsika folded in. |
| New dependency | `QuestPDF` 2026.9.0. Approved by Ntsika in the M4 plan. Community licence, free under US$1M annual revenue. |

## What was built

- **User-visible:**
  - **Child, `/portfolio` (screen 8):** reached from a new "My projects" nav link and from "See my portfolio" on Home.
    - The four pillar levels and all badges.
    - A card per project, newest activity first. Each card shows a photo of the work as the cover, the title, "Finished" or "In progress · X of Y missions", a mark per pillar (Create, Discover, Engineer, Build, Show) saying whether it has evidence, and a Quest stamp when the project earned one.
    - In-progress cards open the mission player.
    - An empty state with a link back to Home.
    - **Export portfolio (PDF)** downloads the file.
  - **Parent, "My children":** each child tile has a **Download portfolio (PDF)** link.
- **Backend:**
  - **Missions:** `IMissionHistory.GetProjectsForChildAsync` returns every project of a child with its missions in order. It uses 2 queries plus one `IQuestMissions` call per distinct Quest.
  - **Portfolio, view:** `Projects/` has `PortfolioService`, `PortfolioLoader` and the pure `PortfolioViewBuilder`. It serves `GET /me/portfolio`.
  - **Portfolio, PDF:** `Pdf/` has the pure `PortfolioPdfPlanner` (applies the limits), `PortfolioPdfModelBuilder`, the `PortfolioPdf` QuestPDF document and `PortfolioPdfService`. It serves `GET /me/portfolio.pdf` and `GET /parent/children/{childId}/portfolio.pdf`.
  - **Storage:** `IEvidenceStorage.DownloadAsync` checks a photo's size before it reads any bytes.
- **Frontend:**
  - `features/portfolio/projects/`: `MyProjects`, `ProjectCard`, `PillarMarks`, `PdfDownloadLink`, `PortfolioUnavailable`, and the helpers in `projectsView.ts`.
  - The S4.2 `PillarLevels` and `BadgeRow` are reused with a heading prop.
  - The route `app/(child-app)/portfolio/page.tsx`.
- **Tests:**
  - **Unit (780):** view building (status, pillar order, cover choice, stamp), PDF planning (20 projects, 60 photos, 3 per mission), the PDF renders (`%PDF`, page count, emoji, long text, under 10 MB), and filename slugs.
  - **Integration (343):** the empty portfolio, a finished Quest with real photos (stamp, all five pillars, a cover link that downloads), PDF headers and content, a bad photo skipped, parent own-child 200 and other-family 404, sibling isolation, logs free of names and links, and wrong-actor refusals.
  - **Vitest (191).**
  - **Playwright `s4.3-my-projects-pdf.spec.ts`:**
    1. A fresh child sees the empty state.
    2. A child finishes a whole Quest with photos, then opens "See my portfolio".
    3. The card shows Finished, the stamp and all five marks.
    4. Both the child and parent PDF downloads start with `%PDF`.
  - Full e2e: 13 of 13, run twice.

## Why

The M4 plan's "done when" is: a finished Quest appears with evidence from all four pillars and a stamp, and the PDF downloads. Until now the child's work (photos, voice notes, reflections) was only visible one mission at a time. My projects gives the child one place that shows what they've built. The PDF is something a parent can keep, print or show a teacher. It is the first output of the "builders" mission that leaves the app.

## How it works

### Data flow

**My projects.**
1. The server page calls `GET /me/portfolio`.
2. `PortfolioLoader` gathers three things in one request:
   - levels and badges from S4.2's `ProgressService`;
   - the child's projects from `IMissionHistory.GetProjectsForChildAsync`;
   - the child's Ready evidence from Portfolio's own table.
3. `PortfolioViewBuilder` works out the following, with no database access:
   - each card's status;
   - which pillars have evidence (any photo or voice note on a mission of that project);
   - the cover, which is the latest photo and never a voice note;
   - the stamp, from the `quest-stamp-{assignmentId}` badge.
4. Cover links are 5-minute read links (D-028).

**PDF.**
1. The same loader runs.
2. `PortfolioPdfPlanner` picks what fits within the limits: 20 projects, 60 photos and 3 per mission, newest first.
3. Only the planned photos are downloaded, 4 at a time. A photo is skipped and logged by id, and never fails the whole PDF, if any of these is true:
   - it is over 2 MB;
   - it would exceed the 40 MB budget;
   - it is missing from storage, or storage refuses the read;
   - it can't be decoded.
4. `PortfolioPdf` lays out the document:
   - a cover page (name, date, the four pillars with levels and "N missions checked", and the badges);
   - then one section per project, each starting on a new page. Every mission shows its pillar chip, title, reflection, up to 3 photos and "Voice note" lines.
   - A mission's heading always stays on the same page as its photos (`EnsureSpace`).
5. The response is `application/pdf` with `Content-Disposition: attachment; filename=portfolio-<slug>-<date>.pdf` and `Cache-Control: no-store`.

### Key files

| File | Role |
| --- | --- |
| `Modules/Missions/History/MissionHistoryReader.cs` | Projects with their missions in order, through `IMissionHistory` |
| `Modules/Portfolio/Projects/PortfolioViewBuilder.cs` | Card status, pillar marks, cover and stamp (pure) |
| `Modules/Portfolio/Pdf/PortfolioPdfPlanner.cs`, `PortfolioPdfLimits.cs` | What goes into the PDF, and the limits |
| `Modules/Portfolio/Pdf/PortfolioPdf.cs` | The QuestPDF layout |
| `Modules/Portfolio/Pdf/PortfolioPdfService.cs` | Photo downloads and rendering |
| `frontend/features/portfolio/projects/components/MyProjects.tsx` | Screen 8 |

### Domain and safety rules enforced

- **Rule 1:** each card and the PDF show all four pillars plus Show. The stamp needs evidence on every mission (from S4.2).
- **Rule 6, minimal child data:** the PDF and the JSON hold only the child's display name. There is no surname, no email and no ids. Logs hold ids and counts only, which is tested: no name and no `sig=`.
- **Text:** AI and child text is drawn as plain text. Emoji can't crash the PDF, because `ThrowOnMissingTextGlyphs=false` draws an empty box instead.
- **Tenancy:** the child routes use the session's child. The parent route returns 404 `child_not_found` outside the family. Child sessions and kid mode are refused on parent routes. All tested.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Server PDF with QuestPDF | Browser print-to-PDF | The same file on every phone, with real downloads (Ntsika's card) | A new package, and CPU on the API. Community licence is free under US$1M revenue; revisit at that size. |
| Rendered during the request | A background job and a stored PDF | Simple, always up to date, small at these limits | Nothing caps how many PDFs render at once across requests. Add a limit before launch (S5.1). |
| A white page with the default Lato font | The app's dark theme, Space Grotesk and Inter | Saves ink, needs no font files, and works in the bare aspnet image | Looks less like the app. |
| Limits: 20 projects, 60 photos, 3 per mission, a 40 MB budget | No limits | Bounded time, memory and file size (under 10 MB) | Very active children lose their oldest projects from the PDF, with a note saying so. |
| Plain `<a href download>` | Fetch a blob in JavaScript | Same-origin cookie through the `/api` rewrite, no client code | No in-page progress while the file is made. |
| Reuse `ProgressService` inside the loader | One combined query | Reuses S4.2 and keeps the rules in one place | Mission history and child names are read twice per request. A tidy-up if it ever matters. |

**Container check:** QuestPDF ships its own native libraries and bundled fonts. The backend agent ran the published API's PDF code inside `mcr.microsoft.com/dotnet/aspnet:10.0`, both as root and as the image's app user, and it produced a valid PDF. No Dockerfile change was needed. A real `docker build` couldn't run in the sandbox, so the staging deploy is the final check.

## Known limitations and follow-ups

- **No concurrency cap.** Nothing limits how many PDFs render at once. Suggested for S5.1 (rate limits).
- **Skill trees look different from the mock.** They are 2×2 tiles (reused from S4.2) rather than the bars on screen 8.
- **Photos are decoded twice,** once to check them and once to render. That's fine at 60 photos.
- **Newest-first ordering of several projects** is tested in unit tests only.
- **Read-only filesystem.** QuestPDF needs a writable temp folder. If infra ever makes the root filesystem read-only, set `QuestPDF.Settings.TemporaryStoragePath`.

## How to try it

1. On staging, as a child, finish a whole project with a photo on each mission.
2. Open **My projects**: the card shows Finished, all five ticks and the Quest stamp.
3. Press **Export portfolio (PDF)** and open the file. Check the cover page, then one page or more per project, with photos.
4. As the parent, on **My children**, press **Download portfolio (PDF)** for that child.
