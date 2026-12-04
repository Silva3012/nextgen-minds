# NextGen Minds

An AI EdTech web app for children aged 9 to 12. A child picks their interests, AI generates a hands-on
project (a "Quest") that runs through four pillars (Create, Discover, Engineer, Build), a parent approves it,
and the child works through missions, uploads evidence of their work and builds a portfolio.

Mission: train the next generation of builders and business people.

> Status: setup only. No application code yet. Building starts with slice S0.1 (walking skeleton).

## How the repo is organised

| Path | What lives there |
| --- | --- |
| `CLAUDE.md` | Working agreement, domain rules, stack, repo layout and engineering standards. Read this first. |
| `.claude/agents/` | Subagents: backend, frontend, qa, reviewer |
| `.claude/skills/` | `/next-slice` and `/checkpoint` |
| `docs/` | Plan, decisions, orchestration and design references |
| `backend/` | .NET 10 Minimal API modular monolith (added in S0.1) |
| `frontend/` | Next.js App Router, TypeScript, Tailwind (added in S0.1) |
| `infra/` | Bicep for Azure Container Apps, PostgreSQL, Storage, Key Vault, App Insights (added in S0.1) |

## Docs

- [Implementation plan](docs/IMPLEMENTATION_PLAN.md): milestones and vertical slices, in order
- [Decisions](docs/decisions/README.md): one file per decision, with an index (rely only on Accepted entries)
- [Orchestration](docs/orchestration/ORCHESTRATION.md) and [run state](docs/orchestration/RUN_STATE.md)
- [Design](docs/design/README.md): exported app screens
- [Slices](docs/slices/README.md): one folder per slice with its brief, run log and write-up (what, why, how, trade-offs)

## Branches

- `develop` is the default branch and deploys to staging.
- `main` is production, released by Ntsika.
- Work happens on `feature/<slice-id>-<short-name>` branches, one PR per slice into `develop`.
