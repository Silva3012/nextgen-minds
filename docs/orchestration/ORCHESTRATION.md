# Multi-agent orchestration — NextGen Minds

The main Claude Code session is the **Orchestrator**. It plans, delegates, records and opens pull requests. It does not
write feature code itself. Ntsika leads: he approves milestone plans and decisions, and he is the only one who merges.

We build in **vertical slices**: one slice = one user-visible behaviour through API, data, UI and tests, on **one
feature branch** and **one PR into `develop`**. Backend and frontend live in the same repo (`backend/` and `frontend/`).

## Roles

| Role | Who | Owns | Can change | Model |
| --- | --- | --- | --- | --- |
| **Lead** | Ntsika | Direction, approvals, decisions, **merging PRs**, releases | Anything | — |
| **Orchestrator** | Main session | Slice folders (brief, run log, write-up), `RUN_STATE.md`, `RUN_LOG.md`, `docs/decisions/`, slice branches, PRs | `docs/`, branches, PRs (never merges) | your session model |
| **Backend** | `@agent-backend` | API, data, AI pipeline, prompts, evals | `backend/` (incl. `backend/prompts/`, `backend/evals/`), `infra/` | sonnet |
| **Frontend** | `@agent-frontend` | Next.js web app | `frontend/` (not the generated client) | sonnet |
| **QA** | `@agent-qa` | Verifying the slice end to end | tests only | sonnet |
| **Reviewer** | `@agent-reviewer` | Final quality, safety and decision check of the whole slice | nothing (read-only) | opus |

Why these models: building and testing are high-volume, well-specified work where Sonnet is fast and cheaper; the
review is the last line of defence for child safety and architecture, where Opus's judgement is worth the cost.

## Sources of truth (the "on track" system)

| File | What it holds | Who writes it |
| --- | --- | --- |
| `docs/IMPLEMENTATION_PLAN.md` | Milestones and slices with acceptance criteria | Ntsika (Orchestrator proposes edits) |
| `docs/decisions/` | One file per decision (`D-<nnn>-<short-name>.md`), index in `README.md`: Proposed → Accepted / Rejected / Superseded | Orchestrator drafts, **Ntsika accepts** |
| `docs/orchestration/RUN_STATE.md` | Live board: each slice's stage, branch, PR, folder, blockers, next action | Orchestrator, after every step |
| `docs/orchestration/RUN_LOG.md` | Project-level events, one line each with a link (slice started, PR opened, merged, decision accepted, milestone sign-off) | Orchestrator |
| `docs/slices/<slice-id>-<short-name>/` | One folder per slice: `brief.md`, `run-log.md` (handoffs, QA reports, verdicts, PR events) and `writeup.md` (what, why, how, trade-offs). Templates in `docs/slices/_templates/` | Orchestrator |
| Agent memory (`.claude/agent-memory/qa`, `/reviewer`) | Recurring defects and review findings | QA, Reviewer |

Rules that keep the run honest:
- **If it isn't in `RUN_STATE.md`, it isn't happening.** A new session starts by reading it.
- **Only Accepted decisions can be relied on.** A Proposed decision blocks the slices that depend on it.
- Agents never decide silently. Anything not covered by an Accepted decision comes back as "Decisions needed".
- No PR is opened without QA PASS + Reviewer APPROVE + the slice write-up + green build on a branch rebased on `develop`.
- **Agents never merge.** Only Ntsika merges PRs into `develop`; nothing touches `main` except Ntsika's releases.

## The slice loop

```mermaid
flowchart LR
  P[Pick next slice] --> BR[Brief + create<br/>feature branch]
  BR --> BE[Backend:<br/>contract, API, unit tests]
  BE --> FE[Frontend:<br/>screen on that API]
  FE --> QA[QA:<br/>slice end to end]
  QA -->|FAIL| BE
  QA -->|PASS| RV[Reviewer:<br/>whole slice diff]
  RV -->|CHANGES| BE
  RV -->|APPROVE| WU[Slice write-up<br/>in docs/slices]
  WU --> PR[Push, open PR<br/>to develop]
  PR --> N[Ntsika merges]
  N --> S[Staging deploys] --> P
  BE -.decision needed.-> DEC[Draft decision,<br/>ask Ntsika]
  FE -.decision needed.-> DEC
```

1. **Pick** the next `todo` slice whose dependencies are merged and whose decisions are Accepted.
2. **Brief + branch:** `git fetch origin && git checkout -b feature/<slice-id>-<short-name> origin/develop`. Create
   `docs/slices/<slice-id>-<short-name>/` with `brief.md` and `run-log.md` from `docs/slices/_templates/`, fill the brief,
   link the folder in `RUN_STATE.md`, and add one line to `RUN_LOG.md`. Set the slice `backend`.
   From here, every handoff, QA report and verdict is pasted into the slice's `run-log.md`.
3. **Backend** (skip if the slice has no backend part): delegate with the brief. The agent defines the contract
   (DTOs + OpenAPI) first, implements it, adds unit tests, commits on the slice branch, returns a HANDOFF.
4. **Frontend** (skip if no frontend part): delegate with the brief + backend handoff. The agent regenerates the typed
   client from this branch's API, builds the screen, commits on the same branch, returns a HANDOFF.
   A contract gap goes back to Backend (step 3) — the frontend never works around it.
5. **QA:** delegate on the slice branch. FAIL → send each defect to the agent that owns the file (step 3 or 4).
6. **Review:** delegate on the slice branch. CHANGES REQUESTED → route each blocking item to its owner.
7. **Write-up:** copy `docs/slices/_templates/writeup.md` to `docs/slices/<slice-id>-<short-name>/writeup.md` and fill it from the
   brief, handoffs, QA report, review verdict and diff: what was built, why, how it works, trade-offs, limitations and
   how to try it. Commit it on the slice branch (`docs: add the <slice-id> write-up`). Why after review: it then
   describes what actually ships, and review fixes don't leave it stale.
8. **PR:** rebase on the latest `develop`, rerun the build and tests, `git push -u origin feature/<slice-id>-<short-name>`,
   `gh pr create --base develop` with the brief, both handoffs, QA report, review verdict and a link to the write-up in the body.
   Set the slice `pr-open`. **The Orchestrator never merges.**
9. **Ntsika merges** → staging deploys. `/checkpoint` sees the merge, sets the slice `done`, logs it.
   PR review comments from Ntsika become a follow-up brief on the same branch (status `changes`); update the write-up if the fix changes what it says.
10. **Decision needed** at any step: draft `docs/decisions/D-<nnn>-<short-name>.md` from `docs/decisions/_TEMPLATE.md`
   as `Proposed` (with **Raised in** set to the slice), add its row to `docs/decisions/README.md`, link it from the slice's
   `run-log.md`, set the slice `blocked`, ask Ntsika.
11. **Loop limit:** if a slice goes back from QA or review 3 times, stop and ask Ntsika (the brief is probably wrong).

### One slice at a time
Agents work in the primary checkout on the slice branch, one after another (Backend → Frontend → QA → Reviewer), so they
never collide on files. Only one slice is in flight. Why: you merge every PR yourself, so a queue of open PRs only
creates rebase work; and backend and frontend inside a slice depend on each other anyway.
If you want a second slice running, the Orchestrator can create a separate worktree
(`git worktree add ../ngm-<slice-id> -b feature/<slice-id>-<short-name> origin/develop`) and run its loop there; ask for it explicitly.

## Human gates (Ntsika)

| Gate | When |
| --- | --- |
| Milestone plan | Before the first slice of a milestone |
| Slice brief | Before a slice's brief (and any decision text it adds) is committed or any agent starts on it |
| Decisions | Any `Proposed` decision in `docs/decisions/` |
| New dependency | Any NuGet/npm package |
| Loop limit | A slice fails QA/review 3 times |
| Merge PR | Every slice PR into `develop` (this deploys to staging) |
| Milestone sign-off | All slices `done`, milestone "Done when" met on staging → tag `m<N>-done` on `develop` |
| Release | Merging `develop` into `main` (production): yours alone, outside the agent loop |

## Branching and environments

| Branch | Purpose | Who writes to it | Deploys to |
| --- | --- | --- | --- |
| `feature/<slice-id>-<short-name>` | One slice: backend + frontend + tests | Backend, Frontend, QA (sequentially) | — (CI runs on the PR) |
| `fix/<short-name>` | A bug fix outside a slice (e.g. from staging) | Owning agent, same QA → review → PR loop | — (CI runs on the PR) |
| `develop` (default) | Integration | Only via PRs merged by Ntsika | **Staging** on Azure |
| `main` | Production | Only Ntsika, by release | Production on Azure |

Protect `develop` and `main` on GitHub (require a PR, require CI to pass) so even a mistaken push is refused.

## Slice brief format

Use [`docs/slices/_templates/brief.md`](../slices/_templates/brief.md), saved as `docs/slices/<slice-id>-<short-name>/brief.md`.
The brief is also what the Orchestrator passes to each agent.

Slice size: something you can review in one sitting and demo on staging, about one to three days of work. Split anything bigger.

## Commands
- `/next-slice` — run the loop for the next slice, stopping at human gates.
- `/checkpoint` — reconcile `RUN_STATE.md` with git, GitHub PRs and tests, then post a status summary.
