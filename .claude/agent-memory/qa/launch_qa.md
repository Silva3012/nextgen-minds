---
name: launch-qa
description: S5.3 QA notes - full-journey e2e recipe, how to check seed locally, Bicep staging-name diff
metadata:
  type: project
---

- full-journey.spec.ts reuses helpers; after parentLogsIn use Parent nav links (Check work, My children, Settings), not goto.
- Local library-seed check: take a Quest from `quests."Quests"` (psql user nextgen, db nextgenminds, docker exec), wrap as {interests, sessions, minutesPerSession, ageBand, quest}; API launchSettings forces port 5100 whatever ASPNETCORE_URLS says; avatar values are keys (discover), ageBand 9-10. Delete the seeded row afterwards.
- Evals runner has no Fake provider; seed-file output is covered by SeedFileReportTests and LibrarySeedFileTests.
- Staging-name diff: `git diff origin/develop..HEAD -- infra` and read name lines; no pwsh in sandbox (ps1 not parsed).
