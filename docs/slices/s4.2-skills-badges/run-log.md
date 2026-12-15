# Run log — S4.2 Skills and badges

## 2026-12-15 — started
- M4 plan approved by Ntsika (card, "Go as planned"). D-029 written (per-pillar levels from parent-confirmed missions; badges derived by `IBadgeRule`s).
- S4.1 found mostly built in S3.1 (greeting, current project, next mission, pillar strip, Continue). Proposed folding it: levels card here, portfolio link in S4.3. Waiting on Ntsika's card; working on the recommended option.
- Ntsika (card, 11:12 UTC): S4.1 skipped and folded (levels card here, portfolio link in S4.3).

## 2026-12-15 — backend handoff
- `IMissionHistory` (Missions), `portfolio.MissionConfirmations` (migration AddMissionConfirmations), 3 `IBadgeRule`s, `/me/progress`, `/parent/children/{id}/progress`, `/parent/check-work` (+ `/count`, `/confirm`). `IFamilyChildren.GetProfilesAsync` added. 744 unit, 329 integration.

## 2026-12-15 — frontend, QA, review, write-up
- Frontend: Home cards, /parent/check-work + nav count, levels line on My children. 186 Vitest.
- QA: PASS. New e2e `s4.2-skills-badges.spec.ts`; full e2e 12/12 twice; no flakes.
- Review: APPROVE, no blockers. Took minors: unique-violation `when` filter with named index constant; e2e last step now checks all four pillars (title fixed); Check work list refetches every 4 min so 5-min links stay valid. Left as follow-ups: count cost growth, per-child progress calls, nav component placement, concurrent-confirm test.
- Write-up added.
