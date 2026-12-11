# S2.1b — Random interest picks

| | |
| --- | --- |
| Milestone | M2 follow-up |
| Branch / PR | built on `feature/s2.1b-random-interests`, shipped in [#24](https://github.com/Silva3012/nextgen-minds/pull/24) with S2.2 (Ntsika: "You can push to the same open PR") |
| User story | As a child, I see a fresh mix of interests each time and can shuffle for more or let the app surprise me, so that picking a project feels fun and I find something I care about. |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S2.1 |

## What was built

- **User-visible:**
  - **New project** shows 8 interests drawn at random from 24 on every visit.
  - **Show me others** draws a new 8. Anything the child already picked stays in the first slots.
  - **Surprise me** picks 2 interests for them and says so ("We picked Robots and Oceans for you!").
  - The "Every project uses all four pillars" line stays.
- **Backend:**
  - `QuestInterests` holds 24 interests (key and display word).
  - `GET /quest-requests/interests` (child session) returns `[{ key, label }]`.
  - `POST /quest-requests` accepts any of the 24 keys, with the same rules as before (at most 3, no duplicates).
- **Frontend:**
  - `useInterests` loads the list. `InterestChooser` holds the 8 visible keys and the two buttons.
  - The pure helpers `pickVisible` and `surpriseMe` take an injected random source.
  - The hard-coded list is gone, and the `Interest` type comes from the generated client.
- **Tests:**
  - Backend: a unit test that every interest passes the blocked-term screen, and integration tests for the list (child gets 24 items, adult gets 401).
  - Vitest: 16 selection cases, covering 8 shown, picks kept, no duplicates, unseen first, surprise gives 2 distinct, and short lists.
  - The e2e specs pick the first chip in the "Interests" group instead of "Music".

## Why

Ntsika asked whether the 8 fixed interests drift from the aim of mixing art, science, technology and business. They don't: the interests only set the theme, and `PillarCoverageRule` forces all four pillars plus Show into every Quest. A wider, shuffled list does give children more ways in, and makes picking more fun. Ntsika chose "Bigger list, random 8, shuffle" over a plain reorder or a single surprise button.

## How it works

1. The server owns the one list, so the API's allowlist (`IsKnown`) and the page can't disagree. The prompt receives the display word, as before.
2. The page loads the list with TanStack Query. `InterestChooser` mounts only once the data is in the browser and draws its first 8 in a lazy `useState` initialiser. The server only renders the loading state, so there's no hydration mismatch.
3. `pickVisible(all, picked, previouslyShown, random)` returns the picked keys first, then keys not on the last screen, then the rest if needed. It shuffles with Fisher–Yates and never repeats a key.
4. `surpriseMe(all, random)` returns 2 distinct keys. The form replaces the picks with them and makes them visible.

### Key files

| File | Role |
| --- | --- |
| `backend/.../Quests/Requests/QuestInterests.cs`, `InterestOption.cs` | The 24 interests; allowlist and display words |
| `backend/.../Quests/Requests/QuestRequestEndpoints.cs` | `GET /quest-requests/interests` |
| `frontend/features/quests/interests.ts` | `pickVisible`, `surpriseMe` |
| `frontend/features/quests/components/InterestChooser.tsx` | Visible 8, Show me others, Surprise me |

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Bigger list, random 8 | Shuffle the same 8; only a Surprise button | Real variety, and picks are never hidden | Picked chips jump to the first slots after a shuffle |
| List served by the API | Keep a copy in the frontend | One source of truth for the allowlist | One extra request when the page opens |
| Randomness in the browser after load | Draw on the server per request | No hydration mismatch, simple to test | The page shows a brief "Getting interests…" |
| "Show me others" avoids only the last screen | Cycle through all 24 | Simple | Three taps aren't guaranteed to show all 24 |

## Known limitations and follow-ups

- **Child photos:** Dance, Netball, Cricket, Football and Fashion make "photograph yourself doing it" evidence more likely. Today the safety review ("photo of a person") and the parent's approval catch it (rule 4).
  - Suggested before M3 evidence: a generator prompt version that says evidence is "of the work only, never of the child".
  - Also suggested: Dance and Netball cases in the eval set.
  - Both are suggestions for Ntsika.
- If loading the list returns 401, the page shows "Try again" rather than sending the child to log in.

## How to try it

Run the app locally (fake generator) and log a child in. Open **New project**, then press **Show me others** a few times and **Surprise me**, and generate.
