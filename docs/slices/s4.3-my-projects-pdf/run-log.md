# Run log — S4.3 My projects and PDF export

## 2026-12-15 — started
- S4.2 merged (PR #30, 12:13 UTC). Branch from develop 608de57. QuestPDF approved by Ntsika (M4 plan card). Also carries Home's "See my portfolio" link (S4.1 fold-in).

## 2026-12-15 — backend, frontend, QA, review, write-up
- Backend: `IMissionHistory.GetProjectsForChildAsync`, `/me/portfolio`, `/me/portfolio.pdf`, `/parent/children/{id}/portfolio.pdf`; QuestPDF 2026.9.0 (Community). Verified the PDF renders inside aspnet:10.0 (no Dockerfile change). Parent JSON route skipped (not needed). 780 unit, 343 integration.
- Frontend: `/portfolio` (screen 8), nav "My projects", Home "See my portfolio", parent tile PDF link. 191 Vitest.
- QA: PASS, e2e `s4.3-my-projects-pdf.spec.ts`, full e2e 13/13 twice; PDF pages rendered and checked by eye. Found a mission heading stranded at a page bottom → fixed with `EnsureSpace` (01454e7), re-checked visually.
- Review: APPROVE, no blockers. Took: photos passed as bytes (document disposes them); any storage read failure skips that photo. Follow-ups: cross-request PDF concurrency cap (S5.1), double reads in loader, settings call placement.
- Write-up added.
