# Brief — S0.1b Staging deploy

| | |
| --- | --- |
| Branch | `feature/s0.1b-staging-deploy` |
| Milestone | M0 |
| Depends on | S0.1 (merged) |
| Relevant decisions | [D-012](../../decisions/D-012-environments.md), [D-015](../../decisions/D-015-postgresql.md), [D-016](../../decisions/D-016-staging-hosting.md) (Proposed) |
| Design screen | n/a (reuses the S0.1 home page) |

**User story:** As Ntsika, when I merge a PR into `develop`, the API and web app deploy to a staging URL on Azure, so
every slice can be demoed and signed off on staging (D-012).

Ntsika has only a phone for the one-time Azure setup, so that setup is a single script pasted into Azure Cloud Shell
(bash) in a phone browser. Everything after that is automated by GitHub Actions.

## Acceptance criteria
1. `infra/setup-azure.sh` is one idempotent bash script for Azure Cloud Shell that creates: the resource group, a Key Vault
   holding a generated PostgreSQL admin password (never printed), an Entra app registration + service principal, a
   federated credential for `repo:Silva3012/nextgen-minds:environment:staging`, and a **Contributor** role assignment
   scoped to the resource group only. It prints exactly the three values to add as GitHub secrets:
   `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`. Re-running it changes nothing that already exists.
2. `infra/main.bicep` (+ modules if useful) declares, in the resource group: Log Analytics (daily cap), Application
   Insights, Storage account (Standard_LRS), PostgreSQL 17 Flexible Server Burstable **B1ms**, 32 GB, with one
   database, TLS required and the Azure-services firewall rule; a Container Apps environment (Consumption), and two
   Container Apps: `api` (internal ingress only, port 8080) and `web` (external ingress, port 3000), both scaling
   0→1. The DB admin password comes from the existing Key Vault via `getSecret`; the API's connection string is a
   Container App secret. `az bicep build` passes with no warnings.
3. `backend/Dockerfile` builds and runs the API (`dotnet publish`, ASP.NET runtime image, non-root, port 8080).
4. `frontend/Dockerfile` builds the Next.js app with `output: "standalone"` (non-root, port 3000). `API_BASE_URL`
   (the API's internal URL) is set at build time for the `/api` rewrite and at run time for server-side fetches.
5. `.github/workflows/deploy-staging.yml` runs on push to `develop` and on `workflow_dispatch`: builds both images,
   pushes them to GHCR tagged with the commit SHA, logs in to Azure with OIDC (`environment: staging`), deploys the
   Bicep with those image tags, then checks that `https://<web>/` returns 200 and `GET https://<web>/api/health`
   reports `Healthy` for API and database. It fails with a clear message if the GHCR packages are still private.
6. `infra/README.md` gives phone-friendly steps: run the script, add three secrets, merge, make two packages public,
   re-run; plus how to stop/start the database and how to delete everything.
7. Existing CI stays green; no NuGet or npm package is added.

## Backend part (infra owned by Backend)
`backend/Dockerfile`, `.dockerignore`, `infra/` (script, Bicep, README), `.github/workflows/deploy-staging.yml`.
No API code change expected. The API keeps reading `ConnectionStrings:Postgres`
(env `ConnectionStrings__Postgres`), with `SSL Mode=Require`.

## Contract
None. Existing `GET /health` is the staging check.

## Frontend part
`next.config.ts`: `output: "standalone"`. `frontend/Dockerfile`, `frontend/.dockerignore`. No UI change.

## Tests
- `az bicep build --file infra/main.bicep` clean (or the Bicep CLI); `shellcheck infra/setup-azure.sh` clean; `bash -n`.
- Both Dockerfiles build locally; the API container answers `GET /health` (503 without a DB is fine; 200 with a local
  postgres container); the web container serves `/` and proxies `/api/health` to the API container.
- Workflow YAML is valid (actionlint if available).
- Existing `dotnet test backend` and frontend checks still pass.
- Live Azure deploy cannot be run from the agent environment; it is verified by Ntsika after merge (recorded as such).

## Out of scope
- Production environment and the manual release approval (later, with `main`).
- Application Insights SDK / OpenTelemetry in the API (needs a NuGet decision); custom domain; VNet/private endpoints.
- EF migrations (S1.1), Blob containers and SAS (Portfolio slices).

## Approved dependencies
- None new for NuGet/npm. GitHub Actions used: `actions/checkout`, `azure/login`. Base images: `mcr.microsoft.com/dotnet/sdk:10.0`,
  `mcr.microsoft.com/dotnet/aspnet:10.0`, `node:22-alpine` (listed in D-016).
