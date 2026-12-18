# Staging on Azure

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
