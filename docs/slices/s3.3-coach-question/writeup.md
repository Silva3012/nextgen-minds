# S3.3 — Coach question

| | |
| --- | --- |
| Milestone | M3 — Doing the missions |
| Branch / PR | `feature/s3.3-coach-question` / #29 |
| User story | As a child, each mission shows me one "why do you think…?" question that gets me thinking, never a chat. As a parent, I see those questions before I approve the project. |
| Relevant decisions | [D-027](../../decisions/D-027-coach-questions-in-quest.md), [D-023](../../decisions/D-023-quest-storage.md), [D-024](../../decisions/D-024-ai-cost-limits.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S3.1, S3.2 |

## What was built

- **User-visible:**
  - **Mission player** (screen 7): a coach card under the steps, with a round "?" badge and one open question. It is text only, with no input and no chat. **Listen to the steps** ends with "Think about this: <question>".
  - **Parent Approvals:** "View all N missions" shows each mission's coach question, so the parent approves it along with the rest.
  - **Project review page:** shows each mission's question.
- **Backend:**
  - **Quest schema v2** (`backend/schemas/quest.v2.schema.json`): every mission requires `coachQuestion`, and the mission `key` has a length limit and a pattern, which closes the S3.1 note. The parser reads v1 and v2. New Quests are stored as v2. Old rows and their library copies stay v1.
  - **Validation rules:** five new `IQuestRule`s with error codes `coach.blank`, `coach.notOneQuestion`, `coach.tooManySentences`, `coach.tooLong`, `coach.yesNo`, `coach.personalDetails` and `schema.invalidMissionKey`. The existing reading-level, blocked-activity, allergy and language rules now also check the question. The data lives in `Validation/Data/coach-questions.v1.json` and `QuestRulesOptions`.
  - **Generation:** generator prompt v3 states the same rules, filled from the validator's data. `RequestFidelityCheck` rejects a draft that isn't v2, on the generation path only. Safety review stays v2, because it already reviews the whole Quest JSON.
  - **Fallback:** `CoachFallback` gives one hand-written question per pillar for v1 Quests and for blank questions. It is applied inside Quests (`QuestMissions`, `ApprovalMapper`, `QuestViewMapper`).
  - **Provider schema:** `maxLength` and `pattern` are removed from string nodes before the schema is sent to the AI provider (see the trade-offs).
  - **Fake generator:** all 4 Fake samples now carry coach questions, as v2.
  - **Evals:** the report gains a "Coach questions" section. Each Quest's markdown shows its questions for raters.
- **Frontend:**
  - `CoachCard` component.
  - The speech text includes the question.
  - The approval disclosure and the review mission list show the question.
- **Tests:**
  - Unit: every rule with good and bad cases (including negative contractions, a leading filler word, and innocent words like "address" pinned as known false positives), v1/v2 parsing, schema drift, the fallback passing the rules, Fake samples passing, prompt v3 fully rendered, the provider schema, the eval metric, `NoNewAiCallPathTests`, and the fidelity check rejecting v1.
  - Integration: v2 questions and v1 fallbacks in the player, Approvals and review; a library copy of a v1 Quest; a blank stored question; v1 seeded as real rows.
  - Playwright: `s3.3-coach-question.spec.ts` (review, Approvals, a card on every mission) and `s3.3-coach-read-aloud.spec.ts` (text only, read aloud).
  - Final counts: 715 unit, 316 integration, 171 Vitest, 11 e2e.

## Why

Missions give steps. The coach question is what makes a child think about *why* something works, which is the "Discover" habit we want across all pillars. D-027 changed the plan from a separate coach AI call per mission to questions written together with the Quest. That way every AI word a child sees has passed the validator, the safety review and a parent's yes (rule 4), and no extra paid calls are needed (D-024).

## How it works

### Data flow

```mermaid
sequenceDiagram
    participant G as Generator (prompt v3)
    participant P as QuestGenerationPipeline
    participant V as QuestValidator (+ coach rules)
    participant F as RequestFidelityCheck
    participant S as Safety review v2
    participant DB as quests.Quests
    G->>P: Quest draft (schema v2, coachQuestion per mission)
    P->>V: parse v1|v2 + rules
    P->>F: request fidelity + must be v2
    alt any rejection
        P->>G: retry with [code] path: message
    end
    P->>S: whole Quest JSON
    P->>DB: store SchemaVersion 2
    Note over DB: Parent approves (sees questions) → child plays (sees card)
```

1. **Generation.** Prompt v3 tells the model the rules for each mission's `coachQuestion`: exactly one question, at most 2 sentences and 30 words, open rather than yes/no, no personal details, and no doing the child's work for them. Every number and word list in the prompt comes from the validator's data, so the prompt and the code can't drift apart.
2. **Checking.** The parser checks the schema, then each coach rule runs. `RequestFidelityCheck` makes sure a newly generated draft is v2. A failure goes back to the model as `[coach.xxx] path: message` for a retry, within the existing three attempts. The safety review then reads the whole Quest, coach questions included.
3. **Reading.** `QuestMissions`, `ApprovalMapper` and `QuestViewMapper` give every mission a non-empty `coachQuestion`. When a Quest is v1, or its question is blank, they fill in the fixed question for that pillar. Missions and the frontend never deal with a missing question.
4. **Showing.** The player renders the question as text in an `<aside aria-label="Think about this">`, and Listen appends it to the spoken steps. Approvals and the review page show it under each mission.

### Key files

| File | Role |
| --- | --- |
| `backend/schemas/quest.v2.schema.json` | Schema v2 |
| `backend/prompts/quest-generator/v3.md` | Generator prompt with the coach rules |
| `backend/src/NextGenMinds.Api/Modules/Quests/Validation/Rules/CoachQuestion*.cs` | The coach rules |
| `backend/src/NextGenMinds.Api/Modules/Quests/Validation/Data/coach-questions.v1.json` | Yes/no openers and personal-detail terms |
| `backend/src/NextGenMinds.Api/Modules/Quests/Generation/RequestFidelityCheck.cs` | Generation must produce v2 |
| `backend/src/NextGenMinds.Api/Modules/Quests/CoachFallback.cs` | Fixed questions per pillar |
| `backend/src/NextGenMinds.Api/Shared/Ai/Anthropic/QuestOutputSchema.cs` | Schema sent to the provider |
| `frontend/features/missions/components/CoachCard.tsx` | The card |

### Domain and safety rules enforced

- **Rule 3 (the AI never makes the child's work):** the prompt forbids putting a drawing, story, song, jingle, slogan or pitch inside the question. The question only asks.
- **Rule 4:** the question passes schema → rules → safety review → parent approval along with the Quest.
- **Rule 6:** the personal-details rule refuses questions that ask for a name, address, school, phone, email, age, a selfie or a photo of the child.
- **Rule 7:** there is still no open-ended AI chat and no new AI call. A unit test checks that only the generator and the safety reviewer call the provider.
- **Rule 8:** AiCallLog records the generator as v3.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Questions written with the Quest (D-027) | A separate coach call per mission | Safety-reviewed and parent-approved, with no extra calls | Questions can't adapt to what the child did; revisit if pilots want that |
| Exactly one "?" | Allow two linked questions (as in the design mock) | Simple, deterministic check that suits ages 9–12 | Less nuance |
| Word-list rules for yes/no and personal details | AI judgement | Deterministic and free | False positives ("address a customer", "go to school") cost a retry; false negatives are backed by the safety review and the parent |
| Fallback applied in Quests | In Missions or the frontend | The parent and the child see the same text | — |
| Strip `maxLength` and `pattern` from the provider schema | Send them | An unsupported keyword would fail a paid call; the prompt and `MissionKeyRule` enforce the format | A retry if the model ignores the format |
| Safety review stays v2 | Bump it to v3 | v2 already reviews the whole Quest JSON | — |
| v1 Quests aren't migrated | Backfill questions | No AI cost, and the fallback is good enough | Old projects show generic questions |

## Known limitations and follow-ups

- **Eval run needed (Ntsika):** the slice is not proven against the real model until the eval runs. Run `--limit 1` first, then the full run (about US$0.10). The bar is the same: at least 80% machine pass, with the coach section in the report.
- **Fallback questions are English only.** This is fine while generation is English only.
- **Only one leading filler word is skipped** in the yes/no check ("So now can you…?" passes).
- **Coach questions can't be rated yet.** Ratings come in S4.4.

## How to try it

1. Run `docker compose up -d`, then the API and web app (the Fake generator gives questions on every mission).
2. Make a project and look at the review page: each mission has a question. Send it.
3. As the parent, open Approvals → "View all N missions" to see the questions, then approve.
4. As the child, start the missions: the "?" card is under the steps, and Listen reads it at the end.
5. Real model check, on Windows PowerShell from the repo root, one command at a time:
   - `dotnet run --project backend/evals/NextGenMinds.Evals -- --limit 1`
   - `dotnet run --project backend/evals/NextGenMinds.Evals -- --max-cost-usd 0.50`
