# fix — skeleton flicker after login

| | |
| --- | --- |
| Milestone | Outside the plan (fix branch, reported by Ntsika on staging, 2026-12-23) |
| Branch / PR | `fix/login-skeleton-flicker` / see PR |
| User story | As a parent or child, logging in takes me straight to my page without the screen flashing. |
| Relevant decisions | None new. Follows up [fix-loading-states](../fix-loading-states/writeup.md) (PR 37). |
| Depends on | develop at `ef2f5b0` |

## What was built

- **User-visible:**
  - Signing out and back in on the same tab no longer bounces between the parent area and the sign-in page.
  - After pressing Sign in, Create account, Let's go (PIN) or Open parent area, the button keeps saying "Signing in…" / "Creating…" / "Checking…" until the next page is ready. Before, a generic grey skeleton flashed first.
  - The parent's child tiles no longer show a second, smaller pulsing bar (the levels line) right after the tiles' own skeleton.
- **Frontend:** `SignInForm` and `SignUpForm` call `router.refresh()` after `router.push("/parent")`. The root `app/loading.tsx` is removed. The four auth buttons stay busy until the page changes. `ChildLevelsLine` keeps its space while loading, but shows nothing there.
- **Backend:** no change.
- **Tests:** a new Playwright spec, `e2e/fix-signin-loop.spec.ts`, signs up, signs out, then signs in again with the API slowed by 300 ms. It checks that the page stays on `/parent` and never asks for `/signin`. It fails on `develop` and passes with the fix. Results: 236 unit tests and 23 Playwright specs pass.

## Why

Ntsika saw the app "flicker with the loading skeletons" after logging in on staging. Reproducing it with 400 ms of API latency (roughly staging) showed two separate problems:

1. **A redirect loop.** This is the serious one. After a sign-out followed by a sign-in on the same tab, the URL went `/parent` → `/signin` → `/parent` … every ~400 ms, forever. Each step flashed a skeleton.
2. **A skeleton cascade on a normal sign-in.** First the root's generic skeleton, then the page with the child-tile skeleton, then a small pulsing bar under each tile. Three different shapes in about a second.

Bisecting showed both came from PR 37. The code before it (`da0e80b`) doesn't loop. PR 38 (caching) was not involved.

## How it works

### The loop

- Next.js prefetches links that are on screen. For a dynamic route, a prefetch renders the layouts down to the nearest `loading.tsx` and keeps the result in the browser's router cache. PR 37 added `loading.tsx` under the parent area, so the parent nav's links (`/parent`, Approvals, Check work, Settings) started prefetching the `(parent)` layout.
- Signing out calls `router.replace("/signin")` and `router.refresh()` while the parent nav is still on screen, so its links get prefetched again, now without a sign-in cookie. The `(parent)` layout answers with `redirect("/signin")`, and the router caches that.
- After signing in, `router.push("/parent")` used the cached "go to sign in". `/signin` then saw a signed-in adult and redirected to `/parent`, and round it went.
- **Fix:** after a successful sign-in or sign-up, call `router.refresh()` as well as `router.push`. A refresh drops everything the router cached, so `/parent` is fetched fresh, with the new cookie. The other auth changes already refresh (PIN login, kid mode, sign out, grown-ups gate).

### The cascade

- The root `app/loading.tsx` sat above every area's layout. Moving from sign-in into the parent area showed its generic skeleton while the `(parent)` layout fetched, then the real page. It couldn't know where you were going, so its shape never matched.
- Without it, Next.js keeps the current page on screen until the next one is ready (the normal App Router behaviour). The auth buttons stay busy until then, so the user still sees that something is happening. Each area's own `loading.tsx` still covers moves within that area.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| `router.refresh()` after sign-in / sign-up | Turn off prefetch on the parent nav links | It fixes the cause, a stale cache across an auth change, and matches the other auth flows | One extra server render of the current route. Revisit if Next.js adds a way to clear only the prefetch cache. |
| | Full page reload (`window.location`) after auth changes | Keeps the app feel, no white flash | A reload would also clear in-memory data. It's worth doing for sign-out if a security review asks for it. |
| Remove root `loading.tsx` | Make it match each destination | It can't know the destination | Clicking a plain link into another area (e.g. "Sign in" in the top bar) shows no skeleton while the server answers: the old page just stays. |
| Busy button until the page changes | Reset the label when the API answers | No "Sign in" flash between the API answer and the new page | If navigation ever failed silently, the button would stay busy until reload. Typing a new PIN digit resets the PIN button. |
| Empty space for the levels line while loading | Pulsing bar (PR 37) or nothing (before) | No jump and no extra flash | None found. |

## Known limitations and follow-ups

- The child tiles still show their skeleton briefly while `/api/children` answers. That's one skeleton, in the same shape as the tiles. Suggestion only: fetching the children on the server for the parent home would remove it.
- No automated check of how the screen looks, only of where the URL goes.

## How to try it

On staging: sign in as a parent, sign out, then sign in again on the same tab. You should land on "Welcome, …" once and stay there. Then log a child in: the PIN button says "Checking…" until Home appears with "Hi <name>".
