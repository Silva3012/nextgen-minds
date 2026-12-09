# Design reference

The screens below are exported from the "NextGen Minds — App screens" canvas in Claude Design
(https://claude.ai/artifact/PFAL2u9QvZqrpWZfUVJTQB). Claude Code cannot open that canvas, so these files are the
source of truth for layout, copy and styling inside the repo. If the canvas changes, re-export and replace them in the
same PR as the UI change.

| # | Screen | File | Route (planned) | First built in slice |
| --- | --- | --- | --- | --- |
| 1 | Parent sign-up | `screens/01-parent-signup.html` | `/signup` | S1.1 |
| 2 | Child login | `screens/02-child-login.html` | `/login/child` | S1.3 |
| 3 | Home | `screens/03-home.html` | `/` (child) | S4.1 (shell in S1.3) |
| 4 | Pick interests | `screens/04-pick-interests.html` | `/projects/new` | S2.1 |
| 5 | Your project idea | `screens/05-project-idea.html` | `/projects/new/[requestId]` | S2.2 |
| 6 | Parent approval | `screens/06-parent-approval.html` | `/parent/approvals` | S2.3 |
| 7 | Mission player | `screens/07-mission-player.html` | `/missions/[assignmentId]` | S3.1–S3.3 |
| 8 | My projects | `screens/08-my-projects.html` | `/portfolio` | S4.3 |

## How to read the files
- They are design mockups, not production code. Each file's markup between `<x-dc>` and `</x-dc>` is plain HTML with
  inline styles: read it for structure, spacing, sizes, colours and copy, then rebuild it as React components with
  Tailwind using the tokens in `CLAUDE.md`. Ignore `support.js`, `<helmet>` and the `<script type="text/x-dc">` block.
- Layouts are responsive: a top nav, a `max-width: 1200px` container, and a main area + side panel built with
  `flex-wrap` so the side panel drops below the main content on phones. Keep that behaviour.
- Sample data ("Lwazi", "Juice Lab", "R45") is placeholder content; real data comes from the API.
- Photo areas labelled "Your photo of the work" are placeholders for the child's evidence uploads.
- Where a screen and the domain rules in `CLAUDE.md` disagree, the domain rules win; report the gap.
- The language toggle on screens 4 and 5 (English / isiXhosa) is out of scope for now: Quests are English only (Ntsika, 2026-12-09).
