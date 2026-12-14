# NextGen Minds — Implementation plan (pilot)

We build in **vertical slices**. A slice is one piece of user-visible behaviour, built through every layer —
API, data, UI and tests — on **one feature branch** (`feature/<slice-id>-<short-name>`) and delivered as **one PR into `develop`**.
A slice is done when Ntsika has merged it and it works on staging.

Inside a slice the order is always: **Backend** (contract + API + unit tests) → **Frontend** (screen against that API)
→ **QA** (end-to-end check of the slice) → **Reviewer** → PR.

M0 is the one exception: a walking skeleton plus a generator spike, because nothing user-facing can be built until
both exist. About 10 weeks part-time in total.

---

## M0 — Walking skeleton and generator test (weeks 1–2)

### S0.1 Walking skeleton
- **Backend:** .NET 10 solution per `CLAUDE.md`, `Directory.Build.props` and `.editorconfig` enforcing the C# standards, `docker-compose.yaml` (PostgreSQL + Azurite), `GET /health` returning version + DB status.
- **Frontend:** Next.js app in `frontend/` (TypeScript strict, ESLint strict + Prettier, Vitest + React Testing Library once D-014 is accepted, `features/` structure) with Tailwind design tokens, the top-nav layout, and a home page that shows the API health.
- **Tests / CI:** GitHub Actions on every PR to `develop`: build, test, `dotnet format --verify-no-changes`, `npm run lint`, `npm run typecheck`, `npm test`. Branch protection on `develop` and `main` (set by Ntsika).
- **Done when:** locally, the home page reports a healthy API and database, and CI passes on the PR.

### S0.1b Staging deploy (split from S0.1, approved 2026-12-04)
- **Infra / CI:** deploy API + web to **staging** on merge to `develop` (Bicep for Container Apps, Azure Database for PostgreSQL Flexible Server, Storage, Key Vault, Application Insights). Needs an Azure subscription and GitHub OIDC secrets first.
- **Done when:** the staging URL shows the home page reporting a healthy API and database.

### S0.2 Quest schema and validator
- **Backend:** Quest model as C# records (see **Quest schema**), exported JSON Schema, `QuestValidator` (see **Validation rules**), each rule unit-tested with passing and failing fixtures.
- **Done when:** all rules tested; invalid fixtures return machine-readable reasons.

### S0.3 Generation pipeline — needs D-010 (LLM provider)
- **Backend:** `IQuestGenerator`, `ISafetyReviewer`, `IAiCallLogger`; first provider behind config; prompts `quest-generator/v1.md` and `safety-review/v1.md`; pipeline: generate → validate → retry with reasons (max 3) → safety review.
- **Done when:** a console call produces a validated, safety-reviewed Quest and logs tokens, cost and latency.

### S0.4 Eval runner
- **Backend:** `backend/evals/NextGenMinds.Evals` runs ~20 fixed requests (mixed interests, ages, material limits), writes each Quest as Markdown plus a summary report (pass rate, rule failures, safety flags, cost, latency); `ratings.csv` template for human raters.
- **Done when:** report shows ≥ 80% passing without edits **and** 3–5 parents/teachers' ratings meet the same bar.
**If the bar fails, iterate prompts and rules. Do not start M1.**

---

## M1 — Accounts (week 3)

### S1.1 Parent signs up with consent
- **Backend:** EF Core setup (one `DbContext`, schema per module, migrations, `FamilyId` global query filter); `Family`, `Adult`; ASP.NET Core Identity cookie auth; sign-up records `ConsentGivenAt` + `ConsentVersion`; OpenAPI + client generation script.
- **Frontend:** **Parent sign-up** page (design screen 1); sign-in; parent-area layout.
- **Tests:** sign-up without consent is rejected; sign-in/out works.
- **Done when:** a parent signs up with consent on staging and lands in the parent area.

### S1.2 Parent adds a child
- **Backend:** `Child` entity; `POST/GET /children` (display name, avatar, age band, hashed PIN); `Adult` policy.
- **Frontend:** "My children" in the parent area: add-child form and list.
- **Tests:** tenancy: one family can never read another family's children.
- **Done when:** a parent adds two children and sees only their own.

### S1.3 Child logs in with a PIN
- **Backend:** `POST /auth/child-session`: short-lived child cookie, only when an adult session exists in the browser; 5 wrong PINs → 10-minute lockout; `Child` / `AdultOrChild` policies.
- **Frontend:** **Child login** page (design screen 2): pick avatar, PIN pad, then child Home shell.
- **Tests:** lockout; no child session without an adult session; child can't call adult-only endpoints.
- **Done when:** a child logs in with a PIN on a phone-width browser on staging.

### S1.4 Parent resets a child's PIN (added 2026-12-10, after M1)
- **Backend:** `PUT /children/{id}/pin` (`Adult` policy): new PIN with the same rules as S1.2; clears the lockout; other family's child → 404.
- **Frontend:** "New PIN" for each child in "My children" (PIN + confirm).
- **Tests:** tenancy; lockout cleared; easy PIN refused; the old PIN stops working.
- **Done when:** a parent changes a locked child's PIN and the child logs in with it right away.

### S1.5 Kid mode (added 2026-12-10, after M1)
- **Backend:** "Let a child log in" puts the browser in kid mode; while it is on, adult-only endpoints need the parent's password again, even after a child logs out. A successful adult sign-in ends kid mode.
- **Frontend:** the parent area shows the grown-ups gate whenever kid mode is on.
- **Tests:** after a child logs out, adult endpoints still refuse until the parent signs in again.
- **Done when:** a child who logs out cannot open the parent area without the parent's password.

### S1.6 Playwright smoke test (added 2026-12-10, after M1)
- **Frontend/CI:** `@playwright/test` in `frontend/e2e/`; one M1 flow: parent signs up, adds a child, turns on kid mode, child logs in with the PIN, child logs out, parent area shows the grown-ups gate.
- **CI:** a job that starts PostgreSQL, the API and the web app, then runs the flow at phone width.
- **Done when:** the flow passes in CI on every PR to `develop`.

---

## M2 — Generate and approve Quests (weeks 4–5)

### S2.1 Child picks interests and requests a Quest
- **Backend:** `QuestRequest`; `POST /quest-requests` → `202` + id; `Channel<T>` + `QuestGenerationWorker` running the M0 pipeline; `GET /quest-requests/{id}` status; re-queue unfinished requests on startup.
- **Frontend:** **Pick interests** page (design screen 4): up to 3 interests or "something I noticed", sessions; "generating" state with polling.
- **Also (approved with the M2 plan, 2026-12-11):** "something I noticed" is checked against blocked terms before any AI call; every AI call is stored in `AiCallLog` (rule 8); 5 requests per child per day and a monthly US$ cap (D-024).
- **Tests:** status moves `Queued → Generating → Ready`; a 3-times-failed Quest ends `Failed` with a friendly message.
- **Done when:** a child requests a Quest and sees it become ready, with a fake generator in tests and the real one on staging.

### S2.2 Child reviews the Quest and sends it to a parent
- **Backend:** `Quest` entity (content as versioned JSON); `POST /quests/{id}/regenerate`; "send to parent" moves it to `AwaitingApproval`. Quests are in English (other languages are out of scope for now).
- **Frontend:** **Your project idea** page (design screen 5): missions tagged by pillar, materials, adult-help step, time, new idea, send to parent (the design's language toggle is out of scope).
- **Tests:** every displayed Quest passed validation and safety review.
- **Done when:** a child regenerates once, then sends a Quest to their parent.

### S2.3 Parent approves or rejects
- **Backend:** `POST /quests/{id}/approve`, `/reject` (adult only); approval creates a `QuestAssignment`.
- **Frontend:** **Parent approval** page (design screen 6): checks summary, view missions, approve, ask for a new idea.
- **Tests:** a child cannot approve; no assignment exists without approval.
- **Done when:** sign-up → child → approved Quest takes a parent under 10 minutes.

### S2.4 Reuse approved Quests from the library
- **Backend:** before generating, find an approved Quest with the same age band and overlapping interests, made from picked interests only, never from "something I noticed" text (D-025). Ratings join the match when they exist (M5).
- **Frontend:** show "A project like this already exists. Try it or make a new one."
- **Done when:** a matching request offers the library Quest without a new AI call.

---

## M3 — Doing the missions (weeks 6–7)

### S3.1 Child works through missions
- **Backend:** `MissionProgress`; `GET /assignments/{id}`; `POST /assignments/{id}/missions/{key}/complete`.
- **Frontend:** **Mission player** page (design screen 7): steps, read-aloud, progress, finish mission; Home shows "Continue mission".
- **Done when:** a child completes missions in order and progress shows on Home.

### S3.2 Child adds evidence
- **Backend:** `Evidence`; `POST /evidence/upload-url` (short-lived, write-only SAS for one blob); `POST /evidence` with content-type and size checks; reflections.
- **Frontend:** add photo (resized in the browser), voice note, reflection text.
- **Tests:** uploads never pass through the API; expired SAS is rejected; oversize files are refused.
- **Done when:** a child uploads a photo on a budget Android phone over mobile data.

### S3.3 Coach question
- **Changed by D-027 (2026-12-14):** the Quest generator writes one coach question per mission (prompt v3, schema field, validator rules), so it passes the safety review and parent approval with the Quest. No separate coach call. Older Quests fall back to a fixed question per pillar.
- **Frontend:** the coach question card on the mission page.
- **Done when:** each mission shows one relevant question; no free-text chat exists; an eval run passes the bar.

---

## M4 — Portfolio and progress (week 8)

### S4.1 Home dashboard
- **Backend:** `GET /children/{id}/home` (current assignment, next mission, pillar levels).
- **Frontend:** **Home** page (design screen 3).

### S4.2 Skills and badges
- **Backend:** `SkillLevel` (Spark → Practise → Strong → Expert, linked to evidence, confirmed by an adult); `Badge` rules incl. Quest stamp when all four pillars + Show are evidenced.
- **Frontend:** parent confirms skill levels from evidence; badges appear for the child.

### S4.3 My projects and PDF export
- **Backend:** `GET /children/{id}/portfolio`, `GET /children/{id}/portfolio.pdf` (PDF library: ask before adding).
- **Frontend:** **My projects** page (design screen 8): skill trees, badges, Quest cards, export.
- **Done when:** a finished Quest appears with evidence from all four pillars and a stamp; PDF downloads.

### S4.4 Parent rates a Quest
- **Backend:** `POST /quests/{id}/ratings`, feeding the library and the eval set.
- **Frontend:** rating prompt in the parent area.

---

## M5 — Harden and launch the pilot (weeks 9–10)

### S5.1 Usage tracking, costs and limits
- **Backend:** usage events (generated / approved / rejected / mission completed / evidence uploaded / finished / rated); AI cost per Quest in Application Insights; per-family daily generation limit; rate limiting on auth, PIN and generation.
- **Frontend:** friendly "come back tomorrow" state when the limit is hit.

### S5.2 Privacy
- **Backend:** export-my-family and delete-my-family endpoints (POPIA).
- **Frontend:** privacy notice page; export and delete in parent settings.

### S5.3 Launch readiness
- **Tests:** one Playwright test of the full journey (fake provider); seed the library with the M0-approved Quests.
- **Infra:** production deploy from `main` with manual approval.

### Pilot launch checklist
- [ ] Parent goes from sign-up to an approved Quest in under 10 minutes.
- [ ] Child completes a mission and uploads evidence on a budget Android phone.
- [ ] No Quest reaches a child without validation, safety review and adult approval.
- [ ] Generator evals pass at ≥ 80%.
- [ ] Usage events tracked.
- [ ] Consent flow and privacy notice live and reviewed by a lawyer.
- [ ] AI cost per Quest logged and under budget.

---

## Reference: Quest schema (v1)

```jsonc
{
  "schemaVersion": 1,
  "title": "Juice Lab: The Fresh Stall",
  "drivingQuestion": "How can you make a juice people want to buy...?",
  "ageBand": "9-12",
  "language": "en",                     // "en" only for now ("xh" exists in the v1 schema but is out of scope)
  "interests": ["music", "food"],
  "sessions": 6,
  "minutesPerSession": 45,
  "materials": [{ "item": "cardboard box", "estimatedCostZar": 0 }],
  "estimatedTotalCostZar": 45,
  "adultSteps": ["Cutting fruit"],
  "safetyNotes": ["Check for fruit allergies first"],
  "missions": [
    {
      "key": "m1",
      "order": 1,
      "pillar": "Discover",            // Create | Discover | Engineer | Build | Show
      "title": "Taste-test 3 fruits",
      "steps": ["...", "..."],
      "evidencePrompt": "Photo of your score table",
      "skills": ["fair-testing"],
      "minutes": 40
    }
  ],
  "show": { "audience": "Family market day", "format": "Sell and pitch" }
}
```

## Reference: validation rules (deterministic, unit-tested)

1. Matches the JSON Schema; `schemaVersion` supported.
2. At least one mission for each of Create, Discover, Engineer, Build, and exactly one final `Show` mission.
3. Every material is on the household allowlist; `estimatedTotalCostZar` ≤ R50.
4. No blocked activity terms (open flame, heating, stove, knife without an adult step, mains electricity, chemicals beyond kitchen basics, meeting strangers, online purchases).
5. Food Quests must include an allergy note.
6. Mission minutes fit `minutesPerSession`; mission count fits `sessions`.
7. Steps under a reading-level limit (short sentences, max words per step).
8. Language of the content matches `language` (English only for now).

Each failure returns a machine-readable reason, which is fed back to the generator on retry.
