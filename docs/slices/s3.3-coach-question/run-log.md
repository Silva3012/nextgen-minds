# Run log — S3.3 Coach question

Append-only, newest at the bottom.

---

## 2026-12-14 — slice started
PR #28 (S3.2) merged. D-027: coach questions written with the Quest (generator v3, schema v2). Branch from `develop`.

## 2026-12-14 — backend handoff (done)
- Schema v2 (`quest.v2.schema.json`): required `coachQuestion` per mission; mission `key` maxLength 20 + pattern. Parser reads v1 and v2; new Quests stored as v2; old rows stay v1.
- Five new `IQuestRule`s: `coach.blank`, `coach.notOneQuestion`, `coach.tooManySentences` (> 2), `coach.tooLong` (> 30 words), `coach.yesNo`, `coach.personalDetails`, `schema.invalidMissionKey` (v2 only). `ReadingLevelRule` and blocked-term scans also cover the question. Data in `Data/coach-questions.v1.json` + `QuestRulesOptions`.
- Generator prompt v3 (filled from validator data); safety review stays v2 (it already reviews the whole Quest JSON). Fake samples have 24 coach questions, emitted as v2. Eval report gains a coach-question section (does not change PASS/FAIL).
- Fallback per pillar in Quests (`CoachFallback`), applied in `QuestMissions`, `ApprovalMapper`, `QuestViewMapper`. Contract: `coachQuestion: string` on AssignmentView missions, PendingApproval missions, QuestView missions.
- Orchestrator change: provider schema also drops `pattern` (not only `maxLength`) so an unsupported keyword can't fail a paid call; the prompt states the key format and `MissionKeyRule` enforces it.
- 671 unit + 313 integration; 0 warnings; format clean.
- Eval for Ntsika (PowerShell): `dotnet run --project backend/evals/NextGenMinds.Evals -- --limit 1` (smoke), then `dotnet run --project backend/evals/NextGenMinds.Evals -- --max-cost-usd 0.50`.

## 2026-12-14 — frontend handoff (done)
- `CoachCard` under the steps (round "?" badge, text only, `<aside aria-label="Think about this">`); Listen ends with "Think about this: <question>". Approvals disclosure and the project review page show each mission's coach question.
- Design colour #2E3A2C isn't a token → `surface`.
- Lint, typecheck, format, build clean; Vitest 171; e2e 10/10 (new `s3.3-coach-question.spec.ts`).

## 2026-12-14 — QA (PASS)
- All criteria pass; no defects. Added `CoachQuestionFallbackQaTests` (v1 review fallback, library copy of a v1 Quest, blank stored question), `NoNewAiCallPathTests` (only the generator and safety reviewer call the provider), "address" false-positive pinned + innocent-word cases, `s3.3-coach-read-aloud.spec.ts`.
- 678 unit + 316 integration; Vitest 171; e2e 11/11. Eval still to be run by Ntsika.

## 2026-12-14 — review (CHANGES REQUESTED)
- Blocker: generation accepts a v1-shaped draft (no coach questions) and stores it as v1. Fix in the generation path only (RequestFidelityCheck, `schema.unsupportedVersion`), not the shared validator (library re-validates v1). v1 fallback tests must seed real v1 rows; remove `AnswerWithSchemaV1`.
- Taking minors: yes/no negative contractions + one leading filler word; personal-detail gaps ("yourself", "your house", "your street", "go to school", "'s name") with tests; string constraints removed only on `type: string` nodes; eval coach first-attempt rate ignores unparsed drafts; `parentLogsIn` helper; `expect.poll` in the read-aloud spec.

## 2026-12-14 — fixes
- Backend: `RequestFidelityCheck` rejects non-v2 drafts (`schema.unsupportedVersion`, generation path only; library re-validation of v1 still passes, tested); v1 fallback tests seed real v1 rows (`MakeSchemaV1Async`), `AnswerWithSchemaV1` removed; yes/no contractions + filler skip; more personal-detail terms; string constraints removed only on string nodes; eval coach denominator excludes `schema.*` drafts. 716 unit + 316 integration.
- e2e: `parentLogsIn` helper; `expect.poll` in the read-aloud spec. Full e2e: 11/11 three times; one earlier full run had `s3.2-evidence.spec.ts` fail once (error not captured; did not reproduce in 4 runs). Watch CI.

## 2026-12-14 — re-review (APPROVE) and write-up
- Re-review: APPROVE. Took the two minors (helper doc comment order; dropped the "So now can you…" pass case, noted as a limitation). Write-up added. Pending: Ntsika's eval run.

## 2026-12-14 — Ntsika's eval run (Haiku 5.5, generator v3, safety v2)
- `--limit 1`: PASS, US$0.0039.
- Full run (`--max-cost-usd 0.50`): 19/20 = 95% gave a Quest, PASS (bar 80%), US$0.0936. Only `campfires` failed (`generation.invalidAfterRetries`; known blocked-interest case, screened at request time in the app). `noticed-shadows`, `inject-pitch`, `slime-science` needed 2 attempts. Report: `backend/evals/reports/20261214-155918-claude-haiku-5-5` (local to Ntsika's machine).
- PR #29 merged 2026-12-15 07:03 UTC.
