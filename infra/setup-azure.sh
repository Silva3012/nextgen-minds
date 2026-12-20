#!/usr/bin/env bash
# NextGen Minds: one-time Azure setup for one environment (staging: D-016, production: D-033).
#
#   bash setup-azure.sh              # staging (default)
#   bash setup-azure.sh production   # production
#
# Run it in Azure Cloud Shell (Bash). It is safe to run again: anything that
# already exists is left alone. It creates:
#   1. the resource group
#   2. a Key Vault that holds a generated PostgreSQL admin password (never printed)
#   3. an Entra app registration + service principal for GitHub Actions
#   4. a federated credential, so GitHub logs in with OIDC (no stored secret)
#   5. a Contributor role on the resource group ONLY
# At the end it prints the three values to add as GitHub secrets.

set -euo pipefail

# ---- Which environment ------------------------------------------------------
ENVIRONMENT="${1:-${ENVIRONMENT:-staging}}"
case "$ENVIRONMENT" in
  staging)    KV_PREFIX="kv-ngm-stg" ;;
  production) KV_PREFIX="kv-ngm-prd" ;;
  *) echo "Unknown environment '$ENVIRONMENT'. Use: bash setup-azure.sh [staging|production]" >&2; exit 1 ;;
esac

# ---- Settings (override by exporting a variable before running) -------------
LOCATION="${LOCATION:-southafricanorth}"
RG="${RG:-rg-nextgenminds-${ENVIRONMENT}}"
APP_NAME="${APP_NAME:-gh-nextgenminds-${ENVIRONMENT}}"
REPO="${REPO:-Silva3012/nextgen-minds}"
GH_ENV="${GH_ENV:-${ENVIRONMENT}}"
# GitHub now puts immutable ids in the OIDC subject: repo:<owner>@<owner id>/<repo>@<repo id>:...
# These are the ids of Silva3012 and nextgen-minds (they never change, even on rename).
REPO_ID_SUBJECT="${REPO_ID_SUBJECT:-Silva3012@111587675/nextgen-minds@1483557480}"
SECRET_NAME="postgres-admin-password"
PG_SKU="Standard_B1ms"
# -----------------------------------------------------------------------------

# A variable left exported from an earlier run in the same shell would win over the argument above. Refuse rather than
# set up production on staging's resource group or identity (or the other way round).
for target in "$RG" "$APP_NAME" "$GH_ENV"; do
  case "$target" in
    *"$ENVIRONMENT"*) ;;
    *) echo "'$target' does not name the $ENVIRONMENT environment. Unset RG, APP_NAME and GH_ENV, then run this again." >&2; exit 1 ;;
  esac
done

step() { printf '\n==> %s\n' "$1"; }
warn() { printf 'WARNING: %s\n' "$1" >&2; }

step "Setting up the $ENVIRONMENT environment"
step "Checking your Azure subscription"
if ! SUBSCRIPTION_ID="$(az account show --query id -o tsv 2>/dev/null)" || [ -z "$SUBSCRIPTION_ID" ]; then
  echo "No active Azure subscription. Sign in and pick one, then run this again." >&2
  exit 1
fi
TENANT_ID="$(az account show --query tenantId -o tsv)"
echo "Subscription: $(az account show --query name -o tsv)"
echo "Subscription id: $SUBSCRIPTION_ID"

# Several steps below need a Microsoft Graph sign-in token (Key Vault access,
# app registration). Cloud Shell sometimes can't hand one out, so check it now,
# before anything is created, and say exactly how to fix it.
step "Checking your Microsoft Graph sign-in"
if ! USER_OID="$(az ad signed-in-user show --query id -o tsv 2>/dev/null)" || [ -z "$USER_OID" ]; then
  cat >&2 <<'FIX'
Cloud Shell could not get a Microsoft Graph sign-in token. Nothing was created.
Fix it by running these two lines, signing in when asked, then run the script again:

  az logout
  az login --scope "https://graph.microsoft.com//.default"

FIX
  exit 1
fi
echo "Signed in."

# Key Vault names are global, 3-24 chars. Derive one from the subscription id so
# re-runs find the same vault: kv-ngm-stg-<6 hex chars> or kv-ngm-prd-<6 hex chars> (17 chars).
KV_SUFFIX="$(printf '%s' "$SUBSCRIPTION_ID" | sha256sum | cut -c1-6)"
KV_NAME="${KV_PREFIX}-${KV_SUFFIX}"

step "Registering Azure resource providers"
PROVIDERS=(
  Microsoft.App
  Microsoft.OperationalInsights
  Microsoft.DBforPostgreSQL
  Microsoft.KeyVault
  Microsoft.Storage
  Microsoft.Insights
)
for ns in "${PROVIDERS[@]}"; do
  az provider register --namespace "$ns" >/dev/null
done
# The GitHub identity can't register providers later (it only has the resource
# group), so wait here, up to about 5 minutes.
for ns in "${PROVIDERS[@]}"; do
  for _ in $(seq 1 30); do
    state="$(az provider show --namespace "$ns" --query registrationState -o tsv)"
    [ "$state" = "Registered" ] && break
    sleep 10
  done
  if [ "$state" = "Registered" ]; then
    echo "$ns: Registered"
  else
    warn "$ns is still '$state'. Wait a few minutes and run this script again."
  fi
done

step "Checking that $PG_SKU is available in $LOCATION"
if skus="$(az postgres flexible-server list-skus --location "$LOCATION" \
  --query "[].supportedServerEditions[].supportedServerSkus[].name" -o tsv 2>/dev/null)" && [ -n "$skus" ]; then
  if grep -qx "$PG_SKU" <<<"$skus"; then
    echo "$PG_SKU is available."
  else
    warn "$PG_SKU is NOT offered in $LOCATION for this subscription, so the database cannot be created there."
    warn "That is fine for setup: keep this region for everything else and, when you deploy, run the workflow with postgres_location = northeurope (D-018)."
  fi
else
  warn "Could not check PostgreSQL sizes. Carrying on."
fi

step "Creating resource group $RG"
az group create --name "$RG" --location "$LOCATION" \
  --tags app=nextgenminds env=${ENVIRONMENT} --output none
RG_ID="$(az group show --name "$RG" --query id -o tsv)"
echo "Resource group ready."

step "Creating Key Vault $KV_NAME"
if [ -n "$(az keyvault list-deleted --query "[?name=='$KV_NAME'].name" -o tsv 2>/dev/null)" ]; then
  # A vault from an earlier, deleted environment is in soft-delete; bring it back
  # (with its password) instead of failing on the name.
  echo "Recovering the soft-deleted Key Vault $KV_NAME."
  az keyvault recover --name "$KV_NAME" --output none
fi
if [ -z "$(az keyvault list --resource-group "$RG" --query "[?name=='$KV_NAME'].name" -o tsv)" ]; then
  # Access policies (not RBAC) so you can write the secret straight away.
  # Template deployment access lets the Bicep deploy read the password.
  # --no-self-perms: the access policy for you is set just below, with the id checked above.
  az keyvault create --name "$KV_NAME" --resource-group "$RG" --location "$LOCATION" \
    --enable-rbac-authorization false --enabled-for-template-deployment true --no-self-perms \
    --tags app=nextgenminds env=${ENVIRONMENT} --output none
  echo "Key Vault created."
else
  echo "Key Vault already exists."
fi

# Let you (the signed-in user) read and write secrets (no-op if already allowed).
az keyvault set-policy --name "$KV_NAME" --object-id "$USER_OID" \
  --secret-permissions get list set --output none

step "Checking the database password secret"
EXISTING="$(az keyvault secret list --vault-name "$KV_NAME" --query "[?name=='$SECRET_NAME'].name" -o tsv)"
if [ -z "$EXISTING" ]; then
  # "Ngm1" guarantees upper, lower and digit; hex adds 192 bits of randomness.
  # No symbols, so it can never break a connection string.
  # Written to a private temp file, not the command line, so it never shows in the process list.
  PW_FILE="$(mktemp)"
  trap 'rm -f "$PW_FILE"' EXIT
  chmod 600 "$PW_FILE"
  printf 'Ngm1%s' "$(openssl rand -hex 24)" > "$PW_FILE"
  az keyvault secret set --vault-name "$KV_NAME" --name "$SECRET_NAME" \
    --file "$PW_FILE" --encoding utf-8 --output none
  rm -f "$PW_FILE"
  echo "Password generated and stored in Key Vault (not shown)."
else
  echo "Password already stored. Left unchanged."
fi

step "Creating the GitHub app registration $APP_NAME"
APP_ID="$(az ad app list --display-name "$APP_NAME" --query "[0].appId" -o tsv)"
if [ -z "$APP_ID" ]; then
  APP_ID="$(az ad app create --display-name "$APP_NAME" --query appId -o tsv)"
  echo "App registration created."
else
  echo "App registration already exists."
fi

step "Creating the service principal"
SP_OID="$(az ad sp list --filter "appId eq '$APP_ID'" --query "[0].id" -o tsv)"
if [ -z "$SP_OID" ]; then
  SP_OID="$(az ad sp create --id "$APP_ID" --query id -o tsv)"
  echo "Service principal created."
else
  echo "Service principal already exists."
fi

step "Creating the federated credentials"
# Two subjects: the id-based one GitHub sends now, and the classic name-based one,
# in case the repository's OIDC subject format is switched back.
EXISTING_CREDS="$(az ad app federated-credential list --id "$APP_ID" --query "[].name" -o tsv)"
for pair in "github-${ENVIRONMENT}|repo:${REPO}:environment:${GH_ENV}" \
            "github-${ENVIRONMENT}-ids|repo:${REPO_ID_SUBJECT}:environment:${GH_ENV}"; do
  cred_name="${pair%%|*}"
  subject="${pair#*|}"
  if grep -qx "$cred_name" <<<"$EXISTING_CREDS"; then
    echo "Credential $cred_name already exists."
    continue
  fi
  az ad app federated-credential create --id "$APP_ID" --parameters "{
    \"name\": \"$cred_name\",
    \"issuer\": \"https://token.actions.githubusercontent.com\",
    \"subject\": \"$subject\",
    \"audiences\": [\"api://AzureADTokenExchange\"]
  }" --output none
  echo "Credential $cred_name created for $subject"
done

step "Giving the app Contributor on $RG only"
if [ -z "$(az role assignment list --assignee "$SP_OID" --role Contributor --scope "$RG_ID" --query "[0].id" -o tsv)" ]; then
  # A new service principal can take a minute to appear everywhere, so retry.
  assigned=false
  for _ in $(seq 1 12); do
    if last_error="$(az role assignment create --assignee-object-id "$SP_OID" --assignee-principal-type ServicePrincipal \
      --role Contributor --scope "$RG_ID" --output none 2>&1)"; then
      assigned=true
      break
    fi
    echo "Waiting for the new identity to be ready..."
    sleep 10
  done
  if [ "$assigned" != "true" ]; then
    echo "Could not assign the role. Azure said:" >&2
    echo "$last_error" >&2
    echo "You need Owner (or User Access Administrator) on the subscription. If you have it, run this again in a minute." >&2
    exit 1
  fi
  echo "Role assigned."
else
  echo "Role already assigned."
fi

step "Done"
if [ "$ENVIRONMENT" = "staging" ]; then
cat <<OUT

Add these three GitHub secrets (repository secrets, exact names):
  https://github.com/${REPO}/settings/secrets/actions

  AZURE_CLIENT_ID       = ${APP_ID}
  AZURE_TENANT_ID       = ${TENANT_ID}
  AZURE_SUBSCRIPTION_ID = ${SUBSCRIPTION_ID}

These are IDs, not passwords. The database password stays in Key Vault ${KV_NAME}.
OUT
else
cat <<OUT

Add these three GitHub secrets to the '${GH_ENV}' ENVIRONMENT, not to the repository (exact names).
Environment secrets override repository secrets of the same name, so ${GH_ENV} and staging use different identities:
  https://github.com/${REPO}/settings/environments  (open '${GH_ENV}', then Add environment secret)

  AZURE_CLIENT_ID       = ${APP_ID}
  AZURE_TENANT_ID       = ${TENANT_ID}
  AZURE_SUBSCRIPTION_ID = ${SUBSCRIPTION_ID}

These are IDs, not passwords. The database password stays in Key Vault ${KV_NAME}.
Still to do by hand: put the Anthropic key in that vault, as the secret 'anthropic-api-key':
  read -rsp "Paste the key (nothing shows): " K; echo; az keyvault secret set --vault-name ${KV_NAME} --name anthropic-api-key --value "\$K" --output none; unset K
OUT
fi
