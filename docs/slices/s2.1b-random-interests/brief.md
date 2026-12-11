# Brief — S2.1b Random interest picks

| | |
| --- | --- |
| Branch | `feature/s2.1b-random-interests` |
| Milestone | M2 follow-up (Ntsika chose "Bigger list, random 8, shuffle" on a decision card, 2026-12-11) |
| Depends on | S2.1 |
| Design screen | 4 — Pick interests (same layout; 8 chips) |

**User story:** As a child, I see a fresh mix of interests each time and can shuffle for more or let the app surprise me, so that picking a project feels fun and I find something I care about.

## Acceptance criteria
- The server owns one list of 24 interests (key + label): Football, Music, Animals, Food, Fashion, Gaming, Space, Nature, Drawing, Dance, Cars, Robots, Dinosaurs, Oceans, Weather, Gardening, Insects, Comics, Stories, Puzzles, Cricket, Netball, Inventions, Birds. None of them hits a blocked term (unit test).
- `GET /quest-requests/interests` (Child policy) → `InterestOption[] { key, label }`. `POST /quest-requests` accepts any of the 24 keys (as before: max 3, no duplicates).
- The New project page shows 8 interests chosen at random on each visit.
- **Show me others:** shows a new random 8. Interests the child already picked stay on screen (they fill the first slots); the rest are drawn from the ones not shown last time where possible, so a few taps cover the whole list.
- **Surprise me:** picks 2 random interests for the child (replacing current picks), and makes sure they're visible. The child can still change them.
- The "Every project uses all four pillars" line stays. No hydration mismatch (randomness only on the client or computed once per server request and passed down).
- Buttons 44 px, copy for 9–12, tokens only. The frontend's hard-coded list is replaced by the API list (no duplicate list).

## Tests
- Unit (backend): every interest passes the blocked-term screen. Integration: list endpoint for a child (24 items, key + label), adult 401.
- Vitest: random selection with an injected random source: always 8 (or all if fewer), picked ones kept, no duplicates, "show me others" prefers unseen, "surprise me" picks 2 distinct.
- e2e: existing specs still pass (they click "Music": make them robust to Music not being on screen, e.g. use "Surprise me" or "Show me others" until a known interest appears, or pick the first chip).

## Out of scope
- Interest images/icons, per-child history of interests, changing the prompt.
