---
name: library-qa
description: Recurring checks and gotchas for the quest library (S2.4) and e2e runs
metadata:
  type: project
---

- Library integration tests share one DB per fixture: retire old Approved quests (UPDATE quests."Quests" SET Status='Rejected') in InitializeAsync, or matches leak between tests.
- The e2e suite shares a DB across specs, so older approved quests can create an unexpected library offer; helpers (`generateNewProject`) press "Make a new one".
- One first-run e2e failure (s2.4 family B step, run took 2.4m, likely the 120s step timeout on a cold start) did not reproduce in 5 later runs. If it recurs, suspect timeouts, not logic.
- Guard test `TenantFilterBypassTests` allow-lists the files that may call IgnoreQueryFilters (QuestLibrary, QuestGenerationWorker, QuestRequestProcessor). A new bypass must be added there on purpose.
- Copy flow: Draft copy -> send -> own parent approves; original family gets 404 on approve and never sees the copy in /approvals.
