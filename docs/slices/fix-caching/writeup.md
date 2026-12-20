# fix — Caching for performance

| | |
| --- | --- |
| Milestone | M5 (fix outside a slice) |
| Branch / PR | `fix/caching` / see PR |
| User story | As a parent or child, pages and photos load faster and use less mobile data, and nothing private is kept where it shouldn't be. |
| Relevant decisions | None new. Builds on S3.2 (evidence links), S5.2 (privacy). |
| Depends on | — |

## What was built

Ntsika asked which pages and routes should be cached. An audit of `develop` (da0e80b) found that signed-in pages are rightly
never cached, and picked four small changes (chosen "all four, one fix branch").

- **User-visible:** the landing page no longer waits on the API for every visitor; evidence photos are not downloaded
  again on every re-render; going back to a page you just saw shows it at once.
- **Backend:**
  - `Shared/Http/NoStoreByDefaultExtensions.cs`: every API response gets `Cache-Control: no-store` unless its endpoint set a header.
  - `Modules/Portfolio/Storage/ReadLinkWindow.cs`: read links expire at the end of the *next* five-minute window, so every
    link signed in one window is the same URL; the link carries `Cache-Control: private, max-age=300` (SAS `rscc`).
- **Frontend:**
  - `lib/apiClient.ts`: `createApiClient({ shareForSeconds })` opts one call into the Next.js data cache. Default stays `no-store`.
  - `features/health/api/getHealth.ts`: the landing page's health answer is shared for 60 seconds.
  - `lib/queryClient.ts`: TanStack Query default `staleTime` 30 seconds (`Providers` uses it).
  - `useAddChild` also refreshes the child picker list, which would otherwise wait out the 30 seconds.
- **Tests:** `ReadLinkWindowTests` (unit: same window same expiry, 5–10 minutes left, whole seconds, time-zone safe);
  `NoStoreByDefaultTests` (integration: 200, 401 and 404 all say `no-store`); `EvidenceReadLinkTests` (integration
  against Azurite: same URL twice in one window, fetched blob says `private, max-age=300`); `lib/queryClient.test.ts`.
  Manual check: a production build served 5 landing visits with 1 call to `/health`.

## Why

The apps scale between 0 and 1 replicas, so the slowest thing a visitor meets is a cold API. The public landing page
called `/health` (which also probes the database) on every visit, so every visitor paid for, and waited on, a wake-up.
Evidence photos used a fresh SAS link on every response, so the browser could never reuse a photo it already had:
real money on South African mobile data. TanStack's default `staleTime` of 0 refetched on every remount and tab focus.
And only two endpoints said `no-store`, leaving the rest to browser defaults on shared family computers (POPIA).

## How it works

### Data flow

- **Landing:** `/` (force-dynamic) → `getHealthView` → `createApiClient({ shareForSeconds: 60 })` → `fetch(request, { next: { revalidate: 60 } })`.
  Next.js keeps only 200 answers, so a 503 or failure is asked again on the next visit. After 60 seconds the next visitor
  gets the kept answer while Next.js refreshes it in the background.
- **Photos:** `EvidenceService` / `CheckWorkService` / `PortfolioService` → `AzureEvidenceStorage.CreateReadUrl(blob, now)`
  → expiry `ReadLinkWindow.ExpiresAt(now)` → same URL until the window turns → browser cache hit. The frontend still
  refreshes links every 4 minutes; a link always has at least 5 minutes left.
- **API:** `UseNoStoreByDefault()` runs right after the forwarded-IP step and adds the header in `OnStarting`, so errors
  and 429s are covered too.

### Key files

| File | Role |
| --- | --- |
| `backend/src/NextGenMinds.Api/Shared/Http/NoStoreByDefaultExtensions.cs` | The no-store guard |
| `backend/src/NextGenMinds.Api/Modules/Portfolio/Storage/ReadLinkWindow.cs` | Link expiry window and cache header |
| `frontend/lib/apiClient.ts` | Opt-in shared caching for server calls |
| `frontend/lib/queryClient.ts` | Browser query defaults |

### Domain and safety rules enforced

- Rule 6 (minimal child data) / POPIA: no per-family or per-child answer is ever cached in a shared place. The only shared
  cache entry is `/health`. Photo caching is `private` (that browser only) and short.

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| No Redis, no ASP.NET output cache | Cache API answers server-side | 0–1 replicas: the cache dies on each cold start and there is nothing to share; no slow endpoint found | Revisit if a measured endpoint is slow or we run more than one replica |
| Read links last 5–10 min | Exactly 5 min, new URL each time | Same URL lets the browser reuse photos | A leaked link works up to 10 minutes instead of 5 |
| `no-store` on every API answer | Only on authenticated endpoints | One rule, nothing to forget; public answers are tiny | An endpoint that wants caching must set its own header |
| 30 s default `staleTime` | 0 (TanStack default) or longer | Fewer refetches, mutations still invalidate | Data changed on another device can show up to 30 s late |
| Health shared 60 s | Remove the health box from the landing | Smallest change; S5.3 may redo the landing | Health can be 60 s old |

## Known limitations and follow-ups

- The biggest latency is likely the cold start from scale-to-zero (inference from `infra/modules/apps.bicep`, not
  measured). A production minimum of one API replica belongs to the S5.3 infra work.
- Static assets (`/_next/static`, `next/font`) were already cached by Next.js; no CDN added.
- A cached photo was stored by `<img>` without CORS, so a later CORS `fetch` of the same link fails from cache (Azurite
  and Blob add CORS headers only when asked). The app never fetches read links, only shows them in `<img>`/`<audio>`;
  the S3.2 e2e test that does now fetches with `cache: "no-store"`. A future feature that fetches photos in script
  must do the same, or use `crossorigin` on the `<img>`.

## How to try it

- `curl -I https://<api>/health` shows `Cache-Control: no-store`.
- Open a mission with a photo, open DevTools → Network, re-render or reopen the mission: the photo shows "(disk cache)".
- Open `/` signed out several times: the API logs one `/health` call per minute at most.
