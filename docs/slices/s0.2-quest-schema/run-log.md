# Run log — S0.2 Quest schema and validator

> Append-only, newest at the bottom. One entry per step: handoff, QA report, review verdict, decision raised, PR, merge.
> Paste agent outputs in full under their entry; keep the Orchestrator's own notes to one or two lines.

Entry format:

```
## <YYYY-MM-DD HH:MM> — <event>
<one-line summary; link any decision raised: ../../decisions/D-0xx-<name>.md>
<pasted handoff / report / verdict>
```

---

## 2026-12-04 16:30 — Slice started
Ntsika asked to move on while S0.1b (PR #5) waits on Azure setup. Branch `feature/s0.2-quest-schema` from `develop` (6855bf5). Backend-only slice; no new packages planned.

## 2026-12-04 16:45 — Backend handoff
Done: Quest v1 records, strict parser, 8 `IQuestRule`s, schema export + drift test, 105 unit tests. Integration tests not run by the agent (Docker was down); the Orchestrator started Docker for QA.

```
HANDOFF feature/s0.2-quest-schema — backend
Status: done
What changed:
- Quest v1 records in Modules/Quests/Model (Quest, Mission, Material, ShowPlan, Pillar, QuestLanguage "en"/"xh").
- QuestParser: strict System.Text.Json (unknown/duplicate properties rejected, required + nullable enforced, enums as strings only), schemaVersion must be 1. QuestValidator parses first; on parse failure returns only schema errors, otherwise runs all IQuestRules and returns every error.
- 8 IQuestRule classes registered by AddQuestsModule(configuration): SchemaStructure, PillarCoverage, Materials, BlockedActivities, FoodAllergy, Time, ReadingLevel, Language. Rule data in embedded *.v1.json files; limits in QuestRulesOptions (Quests:Rules, ValidateOnStart).
- Shared Result<TValue, TError> in Shared/Outcomes (namespace Shared.Results would hide ASP.NET's Results).
- Schema exported with JsonSchemaExporter to backend/schemas/quest.v1.schema.json; drift test regenerates and fails with instructions.
Contract: IQuestValidator.Validate(string json) → Result<Quest, IReadOnlyList<QuestValidationError(Code, Message, Path)>>; no endpoints.
Tests: 105 unit tests pass; build 0 warnings; format clean.
Decisions needed: none. To confirm: two-parameter Result; CA1000 pragma on static factories; blocked terms scan all text incl. adultSteps and safetyNotes.
Codes: schema.invalid, schema.unsupportedVersion, schema.duplicateMissionKey, schema.orderInvalid, schema.notPositive, schema.negativeCost, schema.emptyList, schema.blankText, schema.unsupportedAgeBand, pillars.missing, show.notExactlyOne, show.notLast, materials.notAllowed, cost.overLimit, activity.blocked, activity.knifeWithoutAdult, food.missingAllergyNote, time.missionTooLong, time.sessionsExceeded, reading.stepTooLong, reading.sentenceTooLong, language.mismatch.
v1 data: allowlist 76 items (last word singularised); 63 blocked terms (whole word/phrase); knife allowed only if an adultSteps entry mentions knife/cut/slice/chop; 52 food terms, allergy note = safety note containing "allerg"; limits R50, 25 words/step, 15 words/sentence; language = function-word share (en ≥ 0.15, xh ≥ 0.05, and must beat the other). isiXhosa list and fixture need review by a speaker.
```

## 2026-12-04 17:00 — QA round 1: FAIL (1 defect, routed to backend)
All acceptance criteria pass; 146 unit (1 skipped defect probe) + 5 integration tests green; build and format clean. Added `QuestValidatorEndToEndTests.cs` (42 cases through the real DI).
Defect 1 (backend): `BlockedActivitiesRule` scans `safetyNotes`, so a protective note such as "Keep the juice away from the stove." fails with `activity.blocked`. Fix: exclude `safetyNotes` from the scan (adult steps stay scanned: an adult boiling water is still a blocked activity). Unskip `Validate_StoveInProtectiveSafetyNote_Passes`.
Observations: "soldering iron" as a material yields both `materials.notAllowed` and `activity.blocked` (correct, redundant); a 30-word step yields both reading codes (expected).

## 2026-12-04 17:05 — Backend fix for QA defect 1, QA re-check: PASS
`QuestText.InstructionText` (everything except `safetyNotes`) now feeds `BlockedActivitiesRule`; adult steps are still scanned. Probe test unskipped; 3 rule-level tests added (79e33ea).
Re-check by the Orchestrator: `dotnet test backend` → unit 151 passed, 0 skipped; integration 5 passed. Known gap, by design: a safety note that *tells* someone to do a blocked thing ("Heat it on the stove") is not caught by this rule; the S0.3 safety review is the backstop.

## 2026-12-04 17:15 — Review round 1: CHANGES REQUESTED (1 blocking, routed to backend)
Blocking 1 (backend): blocked-term scan misses plurals/inflections ("flames", "ovens", "burnt") and hyphenated phrases ("plug-in", "hot-water"). Fix: match simple suffixes or singularise both sides, treat `-`, `_`, `/` as spaces, add test cases.
Also routed (cheap non-blocking): NFKC-normalise and strip format characters before matching; add terms glue gun, hot glue, heater, hair dryer, scald, burnt, poisonous; fix two test names.
Left as follow-ups: quest-wide knife cover (S0.3 safety review), safety notes reviewed by S0.3, isiXhosa list needs a speaker, coarse food detection.
Decision raised: [D-017 Shared Result shape](../../decisions/D-017-shared-result-shape.md) (Proposed, not blocking this PR per the Reviewer).

## 2026-12-04 17:25 — Backend review fixes
Blocked-term regexes accept an optional s/es/ed/ing suffix (word boundaries kept: "firefly", "gaslight" still pass); `-`, `_`, `/` and dashes scan as spaces; text is NFKC-normalised with format characters stripped; 7 terms added; two tests renamed (3367424, aa0cebe). Orchestrator re-check: unit 178 passed, integration 5 passed, format clean. Known trade-off: some false positives ("fired", "heated").

## 2026-12-04 17:35 — Review round 2: APPROVE
Blocking item 1 resolved; no regressions; unit 178 + integration 5 green. Non-blocking: vacuous soft-hyphen test cases, and "fired"/"firing"/"flamed"/"flaming" slipped past the suffix rule (correction to the 17:25 entry: those were false negatives, not false positives). Both fixed in 52c9533 (182 unit tests). NFKC change to `Normalise` noted in the write-up.

## 2026-12-04 17:40 — Write-up
[writeup.md](writeup.md) added.

## 2026-12-04 17:45 — PR opened
[PR #6](https://github.com/Silva3012/nextgen-minds/pull/6) into `develop`, rebased on 6855bf5; build, format and 182 + 5 tests green.
