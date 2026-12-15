# Brief — S3.3 Coach question

| | |
| --- | --- |
| Branch | `feature/s3.3-coach-question` |
| Milestone | M3 — Doing the missions |
| Depends on | S3.1, S3.2 (merged) |
| Relevant decisions | [D-027](../../decisions/D-027-coach-questions-in-quest.md), [D-023](../../decisions/D-023-quest-storage.md), [D-010](../../decisions/) (model), [D-024](../../decisions/D-024-ai-cost-limits.md) |
| Design screen | 7 — Mission player, the "?" coach card ("Why do you think the shiny side should face in? What would happen with dark paper instead?") |

**User story:** As a child, each mission shows me one "why do you think…?" question that gets me thinking, never a chat. As a parent, I see those questions before I approve the project.

## Acceptance criteria
- Every newly generated Quest has exactly one **coach question per mission**, written by the generator (D-027), so it passes schema validation, the deterministic rules, the safety review and parent approval with the rest of the Quest. **No new AI call** is added anywhere.
- **Coach question rules** (deterministic, in the validator, each its own `IQuestRule`): one question; ends with "?"; at most 2 sentences and each sentence within the existing reading-level word limit; at most ~30 words in total; open question (does not start with "Is/Are/Do/Does/Can/Did/Will" yes/no forms — or explain a simpler equivalent); no blocked terms (existing text scan covers it); does not ask for personal details (name, address, school, phone, photo of the child) — reuse the existing scans where possible.
- **Schema version bump:** `quest.v2.schema.json` (mission gains required `coachQuestion`; mission `key` gets a `maxLength` and simple pattern, closing the S3.1 reviewer note). The parser reads v1 and v2; v1 Quests (and library copies of them) have no coach question.
- **Fallback:** a Quest without coach questions shows a fixed, friendly question per pillar (Create / Discover / Engineer / Build / Show), kept in code (not AI).
- **Player:** the coach card under the steps on screen 7 ("?" badge + question), read aloud with the steps if the child presses Listen (append it after the steps). Text only, no input box, no chat.
- **Parent approval card:** each mission in "View all N missions" shows its coach question, so the parent approves it.
- **Prompts:** `prompts/quest-generator/v3.md` (adds coach-question instructions with the same rules the code checks, filled from validator data as v2 does) and `prompts/safety-review/v3.md` only if v2 does not already review every text field (check; if it reviews the whole Quest JSON, keep v2 and say so). Prompt version in config/constants and `AiCallLog` reflects v3.
- **Fake generator:** all 4 samples gain good coach questions (they must pass the new rules) and are emitted as schema v2.
- **Evals:** the eval runner reports a coach-question pass rate in its report; existing bar (≥ 80% machine pass) still applies. Ntsika runs the full eval locally once (~US$0.10); the cloud session has no API key. Provide the exact PowerShell command in the handoff.

## Backend part
- Quests: schema v2 file + embedded resource, model `Mission.CoachQuestion` (nullable for v1), reader for both versions, new `IQuestRule`s, rule data in the validator's data source (word limits, yes/no openers), `QuestMissions` / `IQuestMissions` expose `CoachQuestion` (fallback applied in Quests so Missions stays dumb — or in Missions; choose and explain), Approval mapper includes it, Review view includes it if cheap.
- Generator: `AnthropicQuestGenerator` on v3 prompt; tool/JSON schema it sends is v2.
- Stored `SchemaVersion` for new Quests = 2. No data migration for old rows (they stay v1).
- Missions `AssignmentView` mission item gains `coachQuestion` (string, never null after fallback).
- Tests: unit tests per new rule (good and bad questions), v1/v2 parsing, fallback per pillar, fake samples pass the full validator, prompt v3 renders with no unfilled placeholders, eval report includes the new metric; integration: assignment view returns coach questions (v2 Quest) and fallbacks (v1 Quest), approval list includes them.

## Frontend part
- Regenerate the client.
- `features/missions`: `CoachCard` under the steps (design screen 7: round "?" badge, question text). Listen reads steps then "Think about this: <question>".
- `features/approvals`: show the coach question under each mission in the disclosure.
- Tokens only, text rendered as text, 44 px where interactive.
- Vitest for any helpers; e2e: the player shows a coach card on every mission; the parent sees coach questions in Approvals.

## Out of scope
Separate coach AI calls, chat, answering the question, coach for library copies of v1 Quests beyond the fallback, rating questions.
