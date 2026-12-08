# S0.1b — Staging deploy

| | |
| --- | --- |
| Milestone | M0 |
| Branch / PR | `feature/s0.1b-staging-deploy` / PR to `develop` (linked in the run log) |
| User story | As Ntsika, when I merge a PR into `develop`, the API and web app deploy to a staging URL on Azure, so every slice can be demoed and signed off on staging. |
| Relevant decisions | [D-012](../../decisions/D-012-environments.md), [D-015](../../decisions/D-015-postgresql.md), [D-016](../../decisions/D-016-staging-hosting.md) |
| Brief / run log | [brief.md](brief.md) · [run-log.md](run-log.md) |
| Depends on | S0.1 |

## What was built

- **User-visible:** after a one-time setup, every merge into `develop` builds both apps, deploys them to Azure (South
  Africa North) and checks that the staging home page loads and `/api/health` reports the API and database as Healthy.
  The staging address is printed in the workflow run's summary.
- **One-time setup:** `infra/setup-azure.sh`, pasted into Azure Cloud Shell from a phone. It creates the resource
  group, a Key Vault holding a generated database password, the GitHub identity (OIDC) with Contributor on that resource
  group only, and prints the three GitHub secrets to add. Steps are in [`infra/README.md`](../../../infra/README.md).
- **Infrastructure as code:** `infra/main.bicep` with `modules/database.bicep` and `modules/apps.bicep`: Log Analytics,
  Application Insights, a storage account, PostgreSQL 17 Flexible Server (B1ms), a Container Apps environment, and two
  Container Apps: `ca-ngm-api-staging` (internal only) and `ca-ngm-web-staging` (public).
- **Container images:** `backend/Dockerfile` (ASP.NET 10, non-root, port 8080) and `frontend/Dockerfile` (Next.js
  standalone output, non-root, port 3000). `frontend/next.config.ts` now sets `output: "standalone"`.
- **Deploy workflow:** `.github/workflows/deploy-staging.yml`: build and push both images to GHCR, check they are public,
  log in to Azure with OIDC, deploy the Bicep, smoke-test.
- **Tests:** no app code changed, so no new unit tests. Verified with `bicep build` + `bicep lint`, `shellcheck`,
  `actionlint`, and a local container run: PostgreSQL 17 + API + web on one Docker network, `/api/health` through the
  web app returned 200 Healthy/Healthy. Existing backend and frontend checks still pass.

## Why

Plan entry M0 / S0.1b, split from S0.1 because it needed an Azure subscription first. D-012 says milestones are signed
off on staging, so nothing in M0 can be "done" until staging exists. Ntsika only had a phone, which shaped the design:
everything that can run in GitHub Actions does, and the rest is one script and three copy-pastes.

## How it works

### Data flow

```mermaid
sequenceDiagram
  participant G as GitHub Actions
  participant R as GHCR
  participant A as Azure (ARM)
  participant K as Key Vault
  participant W as web app (public)
  participant P as api app (internal)
  participant D as PostgreSQL
  G->>R: push api + web images (tag = commit SHA)
  G->>R: anonymous pull check (are the packages public?)
  G->>A: OIDC login (subject repo:Silva3012/nextgen-minds:environment:staging)
  G->>A: deploy main.bicep with the image tags
  A->>K: getSecret postgres-admin-password (template deployment)
  A->>D: create/update server, database, firewall rule
  A->>P: api revision with ConnectionStrings__Postgres as a secret
  A->>W: web revision
  G->>W: GET / and GET /api/health
  W->>P: /api/* rewrite to http://ca-ngm-api-staging
  P->>D: open connection (TLS)
```

A browser only talks to the web app. Next.js rewrites `/api/*` to the API by its app name, which Container Apps
resolves inside the environment. The API is not reachable from the internet.

### Key files

| File | Role |
| --- | --- |
| `infra/setup-azure.sh` / `infra/setup-azure.ps1` | One-time, idempotent setup run by a human: bash in Cloud Shell, or PowerShell on Windows (same steps, same Key Vault name) |
| `infra/main.bicep` | Monitoring, storage, reads the DB password from Key Vault, calls the modules |
| `infra/modules/database.bicep` | PostgreSQL 17 B1ms, database `nextgenminds`, Azure-services firewall rule, TLS required |
| `infra/modules/apps.bicep` | Container Apps environment, the internal API and the public web app, both scaling 0→1 |
| `.github/workflows/deploy-staging.yml` | Images → public check → OIDC login → deploy → smoke test |
| `backend/Dockerfile`, `frontend/Dockerfile` | The two images |
| `infra/README.md` | Phone steps, cost, stop/start the database, delete everything |

### Domain and safety rules enforced

No child data or AI is involved yet. Relevant hygiene: the database password is generated inside Azure and never
printed, stored in GitHub, or put on a command line; GitHub holds only three IDs; the GitHub identity can change only
the staging resource group; the API has no public endpoint; data stays in South Africa (D-016, with POPIA in mind for
later child data).

## Trade-offs

| Choice | Alternative considered | Why this one | Cost / revisit when |
| --- | --- | --- | --- |
| GHCR with public images | Azure Container Registry Basic | Free; the repo is already public and images hold no secrets; no role-assignment rights needed | Ntsika makes 2 packages public once. Revisit if the repo goes private |
| OIDC federated credential | Client secret in GitHub | Nothing to leak or rotate | Bound to the `staging` environment; restrict that environment to `develop` |
| Contributor on the resource group | Owner / subscription scope | Least privilege; Bicep makes no role assignments | Setup needs a human for anything outside the RG (providers, Key Vault) |
| DB password in Key Vault, read by `getSecret` | GitHub secret | Never leaves Azure | One linter suppression where the connection string is built from the secure value |
| Key Vault with access policies | RBAC vault | The creator can write the secret immediately, no role propagation wait on a phone | Move to RBAC if more identities need data access |
| Both apps scale to zero | Keep one replica warm | Stays inside the free Container Apps grant | Cold start of several seconds after idle |
| DB public endpoint, Azure IPs only, TLS | VNet + private endpoint | No network setup or extra cost for staging | Revisit before production or real child data |
| Repo-root build context for the API | `backend/` context | The root `.editorconfig` carries analyzer settings the Release build enforces | The root `.dockerignore` must keep excluding everything but `backend/src` |
| `API_BASE_URL` baked into the web build | Runtime-only value | Next.js compiles rewrites at build time | Renaming the API app needs a web rebuild |

**Cost (D-016):** about $16–20 a month (roughly R300–370), almost all PostgreSQL B1ms. An estimate from list prices;
Azure's price API was blocked from the build environment. Stopping the database drops it to about $4 a month.

## Known limitations and follow-ups

- **OIDC subject:** GitHub now sends an id-based subject (`repo:Silva3012@111587675/nextgen-minds@1483557480:...`); the setup scripts register it alongside the name-based one (fix after the first deploy).
- **First real deploy (2026-12-08) needed four fixes:** the id-based OIDC subject (#7); no B1ms capacity in South Africa
  North in any zone, and no B1s there (#8, #9); the database therefore runs in North Europe while the apps stay in South
  Africa North ([D-018](../../decisions/D-018-staging-database-region.md)), named per region so the failed SA attempt
  doesn't block it (#10). Revisit the region before production.
- The first deploy stops on purpose with "make the packages public"; after that it is automatic.
- Application Insights exists but the API sends no telemetry until an SDK decision (new NuGet package).
- The API connects as the server admin with `SSL Mode=Require` (encrypts, does not verify the certificate). Suggest a
  least-privilege app role and `VerifyFull` with the S1.1 migrations work.
- `appsettings.Development.json` (local Docker password only, not loaded on staging) is in the API image; could be excluded.
- No production environment or release approval yet (with `main`, later).
- Merging while the database is stopped fails the deploy; start it first.

## How to try it

1. Follow [`infra/README.md`](../../../infra/README.md) steps 1–9 in a phone browser (Cloud Shell, then three GitHub secrets).
2. Merge this PR. The **Deploy staging** workflow runs; the first run asks you to make `nextgen-minds-api` and
   `nextgen-minds-web` public, then re-run it.
3. Open the URL in the run's summary. The home page should say the API and database are healthy (the first load after
   idle takes a few seconds).
