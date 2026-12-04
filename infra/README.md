# Staging on Azure

Staging runs on Azure and redeploys every time something is merged into `develop` (decisions D-012 and D-016).
You set it up once, from a phone, with one script and three GitHub secrets.

## One-time setup

1. Open https://shell.azure.com in your phone browser and sign in.
2. Choose **Bash** if it asks.
3. Check the right subscription is active with `az account show`.
4. Read the script first: https://github.com/Silva3012/nextgen-minds/blob/develop/infra/setup-azure.sh
5. Paste this one line into Cloud Shell and press Enter (use the branch name `feature/s0.1b-staging-deploy` instead of `develop` until this is merged):
   `curl -fsSL https://raw.githubusercontent.com/Silva3012/nextgen-minds/develop/infra/setup-azure.sh | bash`
6. Wait for it to finish. It takes a few minutes. It is safe to run again.
7. Copy the three values it prints at the end.
8. Open https://github.com/Silva3012/nextgen-minds/settings/secrets/actions
9. Add three repository secrets with exactly these names: `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`.
10. Create a GitHub environment called `staging` (Settings, Environments, New environment) if it does not exist yet. The deploy job uses it to log in.
11. Merge the PR into `develop`. This starts the **Deploy staging** workflow. You can also start it by hand from the Actions tab.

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

## Delete everything

1. In Cloud Shell: `az group delete --name rg-nextgenminds-staging --yes`
2. Delete the app registration: `az ad app delete --id $(az ad app list --display-name gh-nextgenminds-staging --query "[0].appId" -o tsv)`
3. If you want the Key Vault name back right away: `az keyvault purge --name <vault name>` (otherwise it stays in soft-delete for 90 days).

## How it fits together

- `setup-azure.sh` creates the resource group, a Key Vault with the generated database password, and a GitHub identity (OIDC, no stored secret) that is Contributor on that resource group only.
- `main.bicep` (with `modules/`) creates everything else: Log Analytics, Application Insights, storage, PostgreSQL 17, and the Container Apps `ca-ngm-api-staging` (internal) and `ca-ngm-web-staging` (public).
- The workflow `.github/workflows/deploy-staging.yml` builds the two images, pushes them to GHCR tagged with the commit SHA, deploys the Bicep, then checks `/` and `/api/health`.
- Only the web app is public. It forwards `/api/*` to the API inside the Container Apps environment.
- Staging wakes up slowly (several seconds) after it has been idle, because both apps scale to zero.
