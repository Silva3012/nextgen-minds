# <slice-id> — <short name>

> Slice write-up. Copy this file to `docs/slices/<slice-id>-<short-name>/writeup.md`
> (e.g. `docs/slices/s1.1-parent-signup/writeup.md`) and commit it on the slice branch, in the slice's PR. Write it after the Reviewer approves, so it describes what
> actually shipped. Delete these quoted instructions and any section hint once filled in.

| | |
| --- | --- |
| Milestone | M<N> |
| Branch / PR | `feature/<slice-id>-<short-name>` / #<n> |
| User story | As a <parent/child>, I can <behaviour> so that <outcome>. |
| Relevant decisions | [D-00x](../../decisions/D-00x-<name>.md), … |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | <slice ids> |

## What was built

> The behaviour a user now has, then the pieces that make it up. Plain list, no code dumps.

- **User-visible:** <what a parent or child can now do, and where (route / screen)>
- **Backend:** <endpoints, entities and tables (schema), services, rules, migrations>
- **Frontend:** <routes, feature components, hooks>
- **Tests:** <unit, integration, Playwright: what each proves>

## Why

> The problem this slice solves and why it comes at this point in the plan. Link the plan entry and any domain rule
> (CLAUDE.md, rules 1–8) or decision that shaped it.

## How it works

> Architecture first. Walk one request through the system: UI → API endpoint → module service → data/AI/storage →
> response → UI. Name the classes and files a reader should open first. A small Mermaid sequence diagram is welcome
> when more than two components talk.

### Data flow

### Key files

| File | Role |
| --- | --- |
| | |

### Domain and safety rules enforced

> Which of the non-negotiable domain rules this slice touches, and where in the code each is enforced and tested.

## Trade-offs

> Each meaningful choice: what we picked, what we gave up, and when we would revisit it.

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| | | | |

## Known limitations and follow-ups

> What is deliberately not done (out of scope in the brief), known rough edges, and suggested follow-ups. Suggestions
> only: nothing here is in scope until Ntsika adds it to the plan.

## How to try it

> Steps to see the slice working locally or on staging (seed data, URLs, demo account).
