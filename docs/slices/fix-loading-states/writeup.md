# fix — loading states

| | |
| --- | --- |
| Milestone | Outside the plan (fix branch, asked for by Ntsika on 2026-12-20 during M5) |
| Branch / PR | `fix/loading-states` / see PR |
| User story | As a parent or child, I always see that the app is working after I click, so that I don't tap again or think it broke. |
| Relevant decisions | None new. Follows CLAUDE.md "Every async view has loading, empty and error states" and the design tokens. |
| Depends on | develop at `da0e80b` (after S5.2 and PR 36) |

## What was built

- **User-visible:**
  - Every screen now shows a grey, gently pulsing outline of itself while it loads (a "skeleton"), instead of a blank wait or one line of "Loading…" text.
  - The parent area, sign in, sign up and the child picker had no loading screen at all. Now they do.
  - The child's Home shows "Hi <name>" straight away and fills in the project and progress cards when they arrive.
  - Buttons say what they are doing while they wait: Approving…, Asking…, Confirming…, Finishing…, Opening…, Sending…, Getting a new idea…, Saving… (rating and reflection), Removing…, Logging out…, Signing out…, Starting….
- **Backend:** no change.
- **Frontend:**
  - Shared UI in `components/`: `Skeleton` (one placeholder block), `LoadingRegion` (one screen-reader status around the blocks), `PageSkeleton` (generic heading + card), `CardListSkeleton` (parent cards for Approvals and Check work).
  - Screen-shaped skeletons in their feature folders: `ChildHomeSkeleton`, `ChildPickerSkeleton`, `MissionPlayerSkeleton`, `QuestReviewSkeleton`, `InterestsSkeleton`, `MyProjectsSkeleton`, `ChildTilesSkeleton`, `ParentHomeSkeleton`, `FormCardSkeleton`.
  - Route `loading.tsx` files: root, `(public)`, `(child)/login/child`, `(parent)/parent` and its approvals, check-work and settings pages, `(child-app)` portfolio, missions and project pages. The old `(home)` and `(child-app)` text fallbacks now use `PageSkeleton`.
  - `ChildHomeData` (new async server component) does Home's data fetch inside a `<Suspense>` with `ChildHomeSkeleton` as the fallback.
  - The client views that already had a TanStack Query pending state (mission player, project idea, approvals, check work, child list, child picker, interests, evidence panel) now show the matching skeleton. `ChildLevelsLine` shows a small bar instead of nothing, so the child tile does not jump.
- **Tests:**
  - Vitest: `PageSkeleton` exposes one status with its label. `ApprovalCard` shows "Approving…" / "Asking…" only on the button whose answer is on its way. `CheckWorkCard` shows "Confirming…". 235 unit tests pass.
  - Playwright: the existing 21 end-to-end tests pass unchanged (they find buttons by their normal label, which comes back once the request is done).

## Why

Ntsika asked whether Next.js shows loading UI on its own. It doesn't: you add it. An audit of `develop` found three gaps:

1. No route loading UI for the parent area, sign in, sign up and the child picker. Those pages fetch on the server, so after a click the old page sat still until the server answered.
2. Several buttons were disabled while waiting but kept their label. A 9-year-old tapping **Finish mission** saw no sign that anything was happening, and might tap again or give up.
3. Where loading UI existed, it was one line of muted text, so the page jumped when the content arrived.

Ntsika asked for all three fixes now, as their own PR, separate from S5.3.

## How it works

Loading UI has two sources in this app, and both now use the same skeletons:

```mermaid
sequenceDiagram
    participant U as Browser
    participant N as Next.js server
    participant A as API
    U->>N: navigate to /parent/approvals
    N-->>U: loading.tsx right away (CardListSkeleton)
    N->>A: /auth/me (server component)
    A-->>N: adult
    N-->>U: stream the page (ApprovalsView, a client component)
    U->>A: GET approvals (TanStack Query)
    Note over U: query.isPending → same CardListSkeleton
    A-->>U: list
    Note over U: real cards replace the skeleton
```

- **Server-side waits** (pages and layouts that `await` the API): Next.js wraps each route's page in a React `<Suspense>` and uses that folder's `loading.tsx` as the fallback. A `loading.tsx` sits inside its own folder's layout, so it can't cover that layout's fetch. The root `app/loading.tsx` (top bar + `PageSkeleton`) covers moves between areas, for example sign-in → parent area, where the parent layout's fetch runs first.
- **Client-side waits** (TanStack Query in client components): each view's `isPending` branch renders the skeleton for that screen. The same skeleton is used in the route's `loading.tsx`, so the handover from server to client shows no change in shape.
- **Child Home** uses `<Suspense>` inside the page rather than `loading.tsx`. The child's name is already known from the layout's session check (cached per request), so the greeting renders at once and only the cards wait.
- **Button labels** read the mutation's own state. Where one list has many cards (Approvals, Check work), the view passes the mutation's `variables` down, so only the card being answered says "Approving…". Buttons that navigate away after success (Log out, Sign out, Let a child log in, Start missions, Give me a new idea) keep their busy label after success too, until the next page loads. A refused new idea (the daily limit) goes back to the normal label, and the reason shows below.

### Accessibility

- Every skeleton block is `aria-hidden`. `LoadingRegion` wraps the blocks in `role="status"` with one visually hidden sentence ("Getting your mission"), so a screen reader hears one message, not a list of empty boxes.
- The pulse uses `motion-safe:animate-pulse`, so it stays still when the device asks for less motion (same as `MakingProgress`).
- Colours are tokens only: blocks are `bg-border` on `bg-surface` cards and the page background.

### Key files

| File | Role |
| --- | --- |
| `frontend/components/Skeleton.tsx` | The one placeholder block |
| `frontend/components/LoadingRegion.tsx` | Screen-reader status around a skeleton |
| `frontend/app/loading.tsx` | Fallback while moving between areas |
| `frontend/app/(home)/page.tsx` + `features/child-session/components/ChildHomeData.tsx` | Home's greeting first, cards streamed in |
| `frontend/features/approvals/components/ApprovalsView.tsx` | Example of per-card pending labels via `variables` |
| `frontend/features/*/components/*Skeleton.tsx` | One skeleton per screen, beside the screen it mirrors |

### Domain and safety rules enforced

None of the eight domain rules change. The skeletons render no data, and the child's name on Home comes from the same session call as before.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| Screen-shaped skeletons | One spinner everywhere | Less layout jump. The page feels faster because the shape is already there. | Each skeleton must be kept roughly in step with its screen. A redesign that misses the skeleton looks odd, but doesn't break anything. |
| Skeletons in feature folders, primitives in `components/` | All skeletons in `components/` | Follows the repo rule: shared UI only in `components/`. A skeleton changes with its screen. | `CardListSkeleton` is shared (Approvals + Check work have the same card shape). Split it if those cards drift apart. |
| `loading.tsx` per page in the parent area | One `(parent)/loading.tsx` | Each page gets its own shape. A group-level file would also sit inside the layout, so it couldn't cover more. | More small files. |
| Suspense inside Home's page | Only `loading.tsx` | The greeting shows at once, and only the cards wait. | The landing page (no child) still uses the generic `PageSkeleton` while the health check runs. |
| Busy label kept after a successful navigate-away | Label resets on success | Avoids a flash of "Log out" again before the next page arrives. | If a navigation ever fails silently, the button would stay busy until reload. Today every one of these routes exists. |
| Rate projects stays hidden while loading | Show a skeleton | It is often empty. A skeleton that then vanishes is a worse jump than nothing. | Revisit if most families have finished projects. |

## Known limitations and follow-ups

- No visual regression test. Playwright proves the flows still work, not how the skeletons look. Worth a look at phone and laptop width on staging.
- The "Making your project" screen keeps its own pillar-dot animation (it was already good).
- Suggestion only: a shared `PendingButton` (label + busy label) would remove the repeated `isPending ? "…" : "…"` pattern. Not done here because the buttons have different styles and the change would touch more files than this fix needs.

## How to try it

1. `docker compose up -d`, run the API and `cd frontend && npm run dev`.
2. In Chrome DevTools → Network, set throttling to **Slow 4G**.
3. Sign in as a parent: you see the parent-home skeleton, then Approvals and Check work cards as you move around. Approve a project and the button says "Approving…".
4. Let a child log in: you see the picker skeleton, then Home with the greeting first. Open a mission: you see the player skeleton. Tap **Finish mission**: it says "Finishing…".
