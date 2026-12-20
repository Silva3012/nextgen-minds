# Staging and production on Azure

This page starts with staging. The [Production](#production-d-033) section is further down.

## Staging

Staging runs on Azure and redeploys every time something is merged into `develop` (decisions D-012 and D-016).
You set it up once, from a phone, with one script and three GitHub secrets.

## One-time setup

1. Open https://shell.azure.com in your phone browser and sign in.
2. Choose **Bash** if it asks.
3. Check the right subscription is active with `az account show`.
4. Read the script first: https://github.com/Silva3012/nextgen-minds/blob/develop/infra/setup-azure.sh
5. Paste these two lines into Cloud Shell and press Enter. Until the PR is merged, use `feature/s0.1b-staging-deploy` in place of `develop`.
   ```
   curl -fsSLo setup-azure.sh https://raw.githubusercontent.com/Silva3012/nextgen-minds/develop/infra/setup-azure.sh
   bash setup-azure.sh
   ```
6. Wait a few minutes for it to finish. You can run it again safely.
7. Copy the three values it prints at the end.
8. Open https://github.com/Silva3012/nextgen-minds/settings/secrets/actions
9. Add three repository secrets with exactly these names: `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`.
10. Recommended: in Settings, Environments, `staging`, limit deployment branches to `develop`, so only `develop` can deploy (the environment appears after the first run).
11. Merge the PR into `develop`. This starts the **Deploy staging** workflow, and GitHub creates the `staging` environment by itself. You can also start the workflow by hand from the Actions tab.

### On a Windows computer instead (PowerShell)

Use `setup-azure.ps1` in place of steps 1 to 6. It does the same thing and is just as safe to run again.

1. Install the Azure CLI if `az --version` doesn't work: `winget install --exact --id Microsoft.AzureCLI`, then open a new PowerShell window.
2. Sign in: `az login` (pick your subscription if it asks).
3. Download and run the script (use `develop` in place of the branch name once the PR is merged):
   ```
   cd $HOME
   Invoke-WebRequest https://raw.githubusercontent.com/Silva3012/nextgen-minds/feature/s0.1b-staging-deploy/infra/setup-azure.ps1 -OutFile setup-azure.ps1
   powershell -ExecutionPolicy Bypass -File .\setup-azure.ps1
   ```
   `-ExecutionPolicy Bypass` applies to this one run only; it changes no setting on your computer.
4. Carry on from step 7 above.

## First deploy: make the two packages public

The first run builds the images, then stops with a clear error because GitHub makes new packages private.

1. Open https://github.com/Silva3012?tab=packages
2. Open `nextgen-minds-api`, then Package settings, then Change visibility, then **Public**.
3. Do the same for `nextgen-minds-web`.
4. Re-run the **Deploy staging** workflow (Actions tab, open the failed run, Re-run all jobs).
5. When it is green, open the run. The staging web address is in the **Summary** at the bottom.

The images hold no secrets, so public is fine. You only do this once.

## What it costs

About $16 to $20 a month (roughly R300 to R370). Almost all of it is the PostgreSQL B1ms server and its 32 GB disk.
Container Apps, Log Analytics (capped at 0.15 GB a day) and Application Insights should stay inside the free monthly grants at staging traffic.
This is an estimate from list prices.

## Save money: stop the database

Run in Cloud Shell. A stopped server costs about $4 a month (storage only). Azure starts it again by itself after 7 days.

```
az postgres flexible-server list -g rg-nextgenminds-staging --query "[0].name" -o tsv
az postgres flexible-server stop  -g rg-nextgenminds-staging -n <name from the line above>
az postgres flexible-server start -g rg-nextgenminds-staging -n <name from the line above>
```

While it is stopped, staging shows the home page but `/api/health` reports the database as unhealthy.
Start the server before you merge into `develop`: a deploy fails while it is stopped.

## Delete everything

1. In Cloud Shell: `az group delete --name rg-nextgenminds-staging --yes`
2. Delete the app registration: `az ad app delete --id $(az ad app list --display-name gh-nextgenminds-staging --query "[0].appId" -o tsv)`
3. The Key Vault stays in soft-delete for 90 days. That is fine: running the setup script again recovers it, password and all.

## How it fits together

- `setup-azure.sh` creates the resource group, a Key Vault with the generated database password, and a GitHub identity (OIDC, no stored secret) that is Contributor on that resource group only.
- `main.bicep` (with `modules/`) creates everything else: Log Analytics, Application Insights, storage (a private `evidence` container with CORS for the web app; the API gets the account key as the secret `blob-connection`), PostgreSQL 17, and the Container Apps `ca-ngm-api-staging` (internal) and `ca-ngm-web-staging` (public). The API gets the Application Insights connection string as the plain env var `APPLICATIONINSIGHTS_CONNECTION_STRING` (not a secret: it only says where to send telemetry); without it the API sends no telemetry.
- The workflow `.github/workflows/deploy-staging.yml` builds the two images, pushes them to GHCR tagged with the commit SHA, deploys the Bicep, then checks `/` and `/api/health`.
- Only the web app is public. It forwards `/api/*` to the API inside the Container Apps environment.
- Staging wakes up slowly (several seconds) after it has been idle, because both apps scale to zero.

## If the database can't be created ("RegionalAllocationFailed")

Azure sometimes has no spare capacity for the small B1ms size in South Africa North.

1. Remove the half-made server, if there is one (Cloud Shell or PowerShell with `az`):
   ```
   az postgres flexible-server list -g rg-nextgenminds-staging -o table
   az postgres flexible-server delete -g rg-nextgenminds-staging -n <name from the list> --yes
   ```
2. In GitHub, open Actions, then **Deploy staging**, then **Run workflow**. Set the zone to `1` (then `2`, then `3` if it still fails). Keep the size `Standard_B1ms`.
3. If no zone works, run it again with the size `Standard_B1s` (smaller and cheaper, enough for staging).

Size and zone only matter when the server is first created. After that, every deploy keeps whatever the server already has.

## Database region (D-018)

On 2026-12-08 South Africa North had no capacity for the B1ms database in any zone, and B1s isn't offered there.
The staging database therefore runs in North Europe (`POSTGRES_LOCATION` in the deploy workflow); everything else stays in South Africa North.
To move it back later, delete the server, set `POSTGRES_LOCATION` to blank, and redeploy.

The failed South Africa North attempts left an empty server record (`pg-ngm-staging-4zio7rrflmvmw`) that `az postgres flexible-server list` does not show.
It costs nothing. To remove it: `az resource delete -g rg-nextgenminds-staging -n pg-ngm-staging-4zio7rrflmvmw --resource-type Microsoft.DBforPostgreSQL/flexibleServers`.

## Production (D-033)

Production is the environment real pilot families use. It is built from the same Bicep as staging (`environmentName=production`),
lives in its own resource group (`rg-nextgenminds-production`) with its own Key Vault, database, storage, Container Apps, Log Analytics
and Application Insights, and **only changes when you approve a release**.

### What differs from staging

| | Staging | Production |
| --- | --- | --- |
| Deploys | every merge into `develop`, by itself | every push to `main`, after you approve it on GitHub |
| Resource group, names | `rg-nextgenminds-staging`, `...-staging` | `rg-nextgenminds-production`, `...-production` |
| GitHub identity | `gh-nextgenminds-staging`, repository secrets | `gh-nextgenminds-production`, secrets of the `production` environment only |
| Database region | North Europe (D-018) | South Africa North first (POPIA: child data stays in South Africa), North Europe only if Azure has no capacity |
| API replicas kept running | 0 (wakes slowly after idle) | 1 (always on) |
| Web replicas kept running | 0 | 0 (wakes in a few seconds; set `webMinReplicas` to 1 in `infra/main.bicep` if that annoys families) |
| Monthly AI cost cap (D-024) | US$5 | US$10 |
| Log Analytics cap | 0.15 GB a day | 0.25 GB a day |
| Database backups | 7 days | 7 days (the cheapest; Azure allows up to 35) |

Why the API stays running in production: Quests are made by a background job inside the API, and a family waiting on a Quest or a
child opening a mission should not wait 10 to 20 seconds for a cold start. It costs about US$5 to 6 a month. The web app can
scale to zero because it only serves pages and wakes quickly. These numbers are the `environmentSettings` block at the top of `infra/main.bicep`.

### Your steps, in order

1. **Create the GitHub environment.** Open https://github.com/Silva3012/nextgen-minds/settings/environments, choose **New environment**, name it exactly `production`.
   - Tick **Required reviewers** and add **Silva3012** (you). This is what makes every release wait for you.
   - Under **Deployment branches and tags** choose **Selected branches and tags** and add the rule `main`.
2. **Run the setup script for production** (once; safe to run again). It creates the resource group, the Key Vault with a generated database password (never shown), the `gh-nextgenminds-production` identity, its two federated credentials for the `production` environment, and Contributor on the production resource group only.
   - Cloud Shell (Bash): `curl -fsSLo setup-azure.sh https://raw.githubusercontent.com/Silva3012/nextgen-minds/develop/infra/setup-azure.sh` then `bash setup-azure.sh production`
   - Windows PowerShell: download `setup-azure.ps1` as in the staging steps, then `powershell -ExecutionPolicy Bypass -File .\setup-azure.ps1 -Environment production`
   - It warns that the small database size may not be offered in South Africa North. That is expected (see "Database region" below).
3. **Add the three secrets to the `production` environment** (not to the repository): on the environment page, **Add environment secret**, with the exact names `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` and the values the script printed. They are ids, not passwords. Environment secrets override the repository ones of the same name, so staging keeps using its own.
4. **Put the Anthropic key in the production Key Vault** as the secret `anthropic-api-key`. The script printed the vault name and a command that asks for the key without showing it. A deploy fails until this secret exists.
5. **Release.** Open a pull request from `develop` into `main` and merge it. That starts **Deploy production**. It builds the images, then stops at **Review deployments**: open the run in the Actions tab, choose **Review deployments**, tick `production`, **Approve and deploy**.
6. **Check it.** The run's Summary shows the web address. The smoke test checks `/` and `/api/health` (API and database must both be Healthy).
7. The packages `nextgen-minds-api` and `nextgen-minds-web` are already public from staging. If the first run says a package is not public, make it public as in "First deploy" above.

### Database region

The deploy tries **South Africa North** for the database. If Azure answers `RegionalAllocationFailed` (as it did for staging on 2026-12-08), open Actions, **Deploy production**, **Run workflow** and set `postgres_location` to `northeurope` (and, if needed, `postgres_zone` to `1`, `2`, `3`, or `postgres_sku` to `Standard_B1s`).
The data would then live in Europe, so **tell the lawyer** before real families sign up (D-018).
Once the server exists, every later deploy keeps its region, size and zone by itself; these inputs only matter for the first creation.
A failed attempt can leave a half-made server record: remove it as in "If the database can't be created" above, with `rg-nextgenminds-production`.

### What production costs

About US$21 to 27 a month (roughly R380 to R490) on top of staging's US$16 to 20: the PostgreSQL B1ms server and its disk, plus about US$5 to 6 for the always-on API. Container Apps, Log Analytics and Application Insights should mostly stay inside the free monthly grants at pilot traffic. The AI cap adds at most US$10 in a bad month. This is an estimate from list prices.

### Roll back

The images for every release stay in GHCR, tagged with the commit.

1. Open Actions, **Deploy production**, and pick the last run that was good.
2. Open its **deploy** job and choose **Re-run this job** (not "Re-run all jobs", which builds and pushes the images again). Approve it like any release. That deploys the old commit's images, which are still in GHCR.
3. Then revert the bad change on `main` with a pull request, so the next push does not bring it back.

GitHub only re-runs runs from the last 30 days. For an older release, skip steps 1 and 2: open the revert pull request into `main` straight away; merging it deploys the reverted code like any release.

Database changes are not undone by a rollback: migrations only go forward. If the bad release changed the database, fix it forward instead (a new release) and ask an engineer first.

### Reading the pilot's ratings

Families rate finished projects (stars and a comment). The evals runner can export them for the eval set: see "Export the pilot's ratings" in `backend/evals/README.md`. It needs a temporary firewall rule for your own address on the production database, and you delete it afterwards.
