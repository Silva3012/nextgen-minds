# NextGen Minds: one-time Azure setup for one environment (staging: D-016, production: D-033).
# PowerShell version of setup-azure.sh, for running on Windows (Windows PowerShell 5.1 or PowerShell 7).
#
# Needs the Azure CLI, signed in with `az login`. It is safe to run again: anything that
# already exists is left alone. It creates:
#   1. the resource group
#   2. a Key Vault that holds a generated PostgreSQL admin password (never printed)
#   3. an Entra app registration + service principal for GitHub Actions
#   4. a federated credential, so GitHub logs in with OIDC (no stored secret)
#   5. a Contributor role on the resource group ONLY
# At the end it prints the three values to add as GitHub secrets.
#
# Run:  powershell -ExecutionPolicy Bypass -File .\setup-azure.ps1                          (staging, the default)
#       powershell -ExecutionPolicy Bypass -File .\setup-azure.ps1 -Environment production   (production)
#
# Note: az filters are done in PowerShell (ConvertFrom-Json), not with --query filters,
# because Windows passes az arguments through cmd.exe, which mangles quotes and brackets.

[CmdletBinding()]
param(
    [ValidateSet('staging', 'production')]
    [string]$Environment = 'staging',
    [string]$Location = 'southafricanorth',
    [string]$ResourceGroup = "rg-nextgenminds-$Environment",
    [string]$AppName = "gh-nextgenminds-$Environment",
    [string]$Repo = 'Silva3012/nextgen-minds',
    [string]$GitHubEnvironment = $Environment,
    # GitHub now puts immutable ids in the OIDC subject: repo:<owner>@<owner id>/<repo>@<repo id>:...
    # These are the ids of Silva3012 and nextgen-minds (they never change, even on rename).
    [string]$RepoIdSubject = 'Silva3012@111587675/nextgen-minds@1483557480'
)

$ErrorActionPreference = 'Stop'

$SecretName = 'postgres-admin-password'
$KvPrefix = if ($Environment -eq 'production') { 'kv-ngm-prd' } else { 'kv-ngm-stg' }
$PgSku = 'Standard_B1ms'

function Write-Step([string]$Text) { Write-Host ''; Write-Host "==> $Text" -ForegroundColor Cyan }
function Write-Warn([string]$Text) { Write-Host "WARNING: $Text" -ForegroundColor Yellow }

# Runs az and returns its output as text. Stops with az's own error if it fails.
# az writes warnings to stderr. Windows PowerShell 5.1 turns those into terminating errors
# under 'Stop', so each az call runs with 'Continue' and is judged by its exit code.
function Invoke-Az {
    $ErrorActionPreference = 'Continue'
    $output = & az @args 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "az $($args -join ' ') failed:`n$($output -join "`n")"
    }
    return ($output | Where-Object { $_ -is [string] }) -join "`n"
}

# Runs az and returns $null instead of stopping when it fails.
function Invoke-AzOptional {
    $ErrorActionPreference = 'Continue'
    $output = & az @args 2>$null
    if ($LASTEXITCODE -ne 0) { return $null }
    return ($output -join "`n")
}

function Invoke-AzJson {
    $text = Invoke-Az @args --output json
    if ([string]::IsNullOrWhiteSpace($text)) { return }
    # Emit each item; callers wrap the call in @() to always get an array.
    $text | ConvertFrom-Json | ForEach-Object { $_ }
}

if (-not (Get-Command az -ErrorAction SilentlyContinue)) {
    Write-Host 'The Azure CLI (az) is not installed. Install it with:' -ForegroundColor Red
    Write-Host '  winget install --exact --id Microsoft.AzureCLI'
    Write-Host 'Then open a NEW PowerShell window, run `az login`, and run this script again.'
    exit 1
}

Write-Step "Setting up the $Environment environment"
Write-Step 'Checking your Azure subscription'
$account = Invoke-AzOptional account show --output json
if (-not $account) {
    Write-Host 'Not signed in to Azure. Run `az login`, pick your subscription, then run this again.' -ForegroundColor Red
    exit 1
}
$account = $account | ConvertFrom-Json
$SubscriptionId = $account.id
$TenantId = $account.tenantId
Write-Host "Subscription: $($account.name)"
Write-Host "Subscription id: $SubscriptionId"

# Several steps need a Microsoft Graph token (Key Vault access, app registration).
# Check it now, before anything is created.
Write-Step 'Checking your Microsoft Graph sign-in'
$UserOid = Invoke-AzOptional ad signed-in-user show --query id --output tsv
if ([string]::IsNullOrWhiteSpace($UserOid)) {
    Write-Host 'Could not get a Microsoft Graph sign-in token. Nothing was created.' -ForegroundColor Red
    Write-Host 'Fix it by running these two lines, signing in when asked, then run the script again:'
    Write-Host ''
    Write-Host '  az logout'
    Write-Host '  az login --scope "https://graph.microsoft.com//.default"'
    exit 1
}
$UserOid = $UserOid.Trim()
Write-Host 'Signed in.'

# Key Vault names are global, 3-24 chars. Same derivation as setup-azure.sh:
# kv-ngm-stg-<first 6 hex chars of sha256(subscription id)>, or kv-ngm-prd-... for production.
$sha = [System.Security.Cryptography.SHA256]::Create()
try {
    $hashBytes = $sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($SubscriptionId))
} finally {
    $sha.Dispose()
}
$KvName = "$KvPrefix-" + (-join ($hashBytes[0..2] | ForEach-Object { $_.ToString('x2') }))

Write-Step 'Registering Azure resource providers'
$providers = @(
    'Microsoft.App',
    'Microsoft.OperationalInsights',
    'Microsoft.DBforPostgreSQL',
    'Microsoft.KeyVault',
    'Microsoft.Storage',
    'Microsoft.Insights'
)
foreach ($ns in $providers) {
    Invoke-Az provider register --namespace $ns --output none | Out-Null
}
# The GitHub identity can't register providers later (it only has the resource group),
# so wait here, up to about 5 minutes.
foreach ($ns in $providers) {
    $state = ''
    for ($i = 0; $i -lt 30; $i++) {
        $state = (Invoke-Az provider show --namespace $ns --query registrationState --output tsv).Trim()
        if ($state -eq 'Registered') { break }
        Start-Sleep -Seconds 10
    }
    if ($state -eq 'Registered') { Write-Host "${ns}: Registered" }
    else { Write-Warn "$ns is still '$state'. Wait a few minutes and run this script again." }
}

Write-Step "Checking that $PgSku is available in $Location"
$skuJson = Invoke-AzOptional postgres flexible-server list-skus --location $Location --output json
if ($skuJson) {
    $skuNames = @($skuJson | ConvertFrom-Json | ForEach-Object { $_.supportedServerEditions } |
        ForEach-Object { $_.supportedServerSkus } | ForEach-Object { $_.name })
    if ($skuNames -contains $PgSku) { Write-Host "$PgSku is available." }
    else {
        Write-Warn "$PgSku is NOT offered in $Location for this subscription, so the database cannot be created there."
        Write-Warn 'That is fine for setup: keep this region for everything else and, when you deploy, run the workflow with postgres_location = northeurope (D-018).'
    }
} else {
    Write-Warn 'Could not check PostgreSQL sizes. Carrying on.'
}

Write-Step "Creating resource group $ResourceGroup"
Invoke-Az group create --name $ResourceGroup --location $Location --tags app=nextgenminds env=$Environment --output none | Out-Null
$RgId = (Invoke-Az group show --name $ResourceGroup --query id --output tsv).Trim()
Write-Host 'Resource group ready.'

Write-Step "Creating Key Vault $KvName"
$deleted = Invoke-AzOptional keyvault list-deleted --output json
if ($deleted -and @($deleted | ConvertFrom-Json | Where-Object { $_.name -eq $KvName }).Count -gt 0) {
    # A vault from an earlier, deleted environment is in soft-delete: bring it back (with its password).
    Write-Host "Recovering the soft-deleted Key Vault $KvName."
    Invoke-Az keyvault recover --name $KvName --output none | Out-Null
}
$vaults = @(Invoke-AzJson keyvault list --resource-group $ResourceGroup)
if (@($vaults | Where-Object { $_.name -eq $KvName }).Count -eq 0) {
    # Access policies (not RBAC) so you can write the secret straight away.
    # Template deployment access lets the Bicep deploy read the password.
    # --no-self-perms: the access policy for you is set just below, with the id checked above.
    Invoke-Az keyvault create --name $KvName --resource-group $ResourceGroup --location $Location `
        --enable-rbac-authorization false --enabled-for-template-deployment true --no-self-perms `
        --tags app=nextgenminds env=$Environment --output none | Out-Null
    Write-Host 'Key Vault created.'
} else {
    Write-Host 'Key Vault already exists.'
}

# Let you (the signed-in user) read and write secrets (no-op if already allowed).
Invoke-Az keyvault set-policy --name $KvName --object-id $UserOid `
    --secret-permissions get list set --output none | Out-Null

Write-Step 'Checking the database password secret'
$secrets = @(Invoke-AzJson keyvault secret list --vault-name $KvName)
if (@($secrets | Where-Object { $_.name -eq $SecretName }).Count -eq 0) {
    # "Ngm1" guarantees upper, lower and digit; 24 random bytes as hex add 192 bits.
    # No symbols, so it can never break a connection string. Written to a temp file,
    # not the command line, and deleted afterwards.
    $bytes = New-Object byte[] 24
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    $pwFile = [System.IO.Path]::GetTempFileName()
    try {
        [System.IO.File]::WriteAllText($pwFile, 'Ngm1' + (-join ($bytes | ForEach-Object { $_.ToString('x2') })))
        Invoke-Az keyvault secret set --vault-name $KvName --name $SecretName `
            --file $pwFile --encoding utf-8 --output none | Out-Null
    } finally {
        Remove-Item -LiteralPath $pwFile -Force -ErrorAction SilentlyContinue
    }
    Write-Host 'Password generated and stored in Key Vault (not shown).'
} else {
    Write-Host 'Password already stored. Left unchanged.'
}

Write-Step "Creating the GitHub app registration $AppName"
$apps = @(Invoke-AzJson ad app list --display-name $AppName)
if ($apps.Count -gt 0) {
    $AppId = $apps[0].appId
    Write-Host 'App registration already exists.'
} else {
    $AppId = (Invoke-Az ad app create --display-name $AppName --query appId --output tsv).Trim()
    Write-Host 'App registration created.'
}

Write-Step 'Creating the service principal'
$spJson = Invoke-AzOptional ad sp show --id $AppId --output json
if ($spJson) {
    $SpOid = ($spJson | ConvertFrom-Json).id
    Write-Host 'Service principal already exists.'
} else {
    $SpOid = (Invoke-Az ad sp create --id $AppId --query id --output tsv).Trim()
    Write-Host 'Service principal created.'
}

Write-Step 'Creating the federated credentials'
# Two subjects: the id-based one GitHub sends now, and the classic name-based one,
# in case the repository's OIDC subject format is switched back.
$wanted = [ordered]@{
    "github-$Environment"       = "repo:${Repo}:environment:${GitHubEnvironment}"
    "github-$Environment-ids"   = "repo:${RepoIdSubject}:environment:${GitHubEnvironment}"
}
$creds = @(Invoke-AzJson ad app federated-credential list --id $AppId)
foreach ($credName in $wanted.Keys) {
    $subject = $wanted[$credName]
    if (@($creds | Where-Object { $_.name -eq $credName }).Count -gt 0) {
        Write-Host "Credential $credName already exists."
        continue
    }
    # Passed as a file: JSON on a Windows command line loses its quotes.
    $credFile = [System.IO.Path]::GetTempFileName()
    try {
        $credBody = @{
            name      = $credName
            issuer    = 'https://token.actions.githubusercontent.com'
            subject   = $subject
            audiences = @('api://AzureADTokenExchange')
        } | ConvertTo-Json
        [System.IO.File]::WriteAllText($credFile, $credBody)
        Invoke-Az ad app federated-credential create --id $AppId --parameters "@$credFile" --output none | Out-Null
    } finally {
        Remove-Item -LiteralPath $credFile -Force -ErrorAction SilentlyContinue
    }
    Write-Host "Credential $credName created for $subject"
}

Write-Step "Giving the app Contributor on $ResourceGroup only"
$roles = @(Invoke-AzJson role assignment list --assignee $SpOid --role Contributor --scope $RgId)
if ($roles.Count -eq 0) {
    # A new service principal can take a minute to appear everywhere, so retry.
    $assigned = $false
    $lastError = ''
    $ErrorActionPreference = 'Continue'
    for ($i = 0; $i -lt 12; $i++) {
        $out = & az role assignment create --assignee-object-id $SpOid --assignee-principal-type ServicePrincipal `
            --role Contributor --scope $RgId --output none 2>&1
        if ($LASTEXITCODE -eq 0) { $assigned = $true; break }
        $lastError = $out -join "`n"
        Write-Host 'Waiting for the new identity to be ready...'
        Start-Sleep -Seconds 10
    }
    if (-not $assigned) {
        Write-Host 'Could not assign the role. Azure said:' -ForegroundColor Red
        Write-Host $lastError
        Write-Host 'You need Owner (or User Access Administrator) on the subscription. If you have it, run this again in a minute.'
        exit 1
    }
    $ErrorActionPreference = 'Stop'
    Write-Host 'Role assigned.'
} else {
    Write-Host 'Role already assigned.'
}

Write-Step 'Done'
Write-Host ''
if ($Environment -eq 'staging') {
    Write-Host 'Add these three GitHub secrets (repository secrets, exact names):'
    Write-Host "  https://github.com/$Repo/settings/secrets/actions"
} else {
    Write-Host "Add these three GitHub secrets to the '$GitHubEnvironment' ENVIRONMENT, not to the repository (exact names)."
    Write-Host "Environment secrets override repository secrets of the same name, so $GitHubEnvironment and staging use different identities:"
    Write-Host "  https://github.com/$Repo/settings/environments  (open '$GitHubEnvironment', then Add environment secret)"
}
Write-Host ''
Write-Host "  AZURE_CLIENT_ID       = $AppId"
Write-Host "  AZURE_TENANT_ID       = $TenantId"
Write-Host "  AZURE_SUBSCRIPTION_ID = $SubscriptionId"
Write-Host ''
Write-Host "These are IDs, not passwords. The database password stays in Key Vault $KvName."
if ($Environment -ne 'staging') {
    Write-Host 'Still to do by hand: put the Anthropic key in that vault, as the secret anthropic-api-key (it asks without showing the key):'
    Write-Host "  `$k = Read-Host 'Anthropic key' -AsSecureString; az keyvault secret set --vault-name $KvName --name anthropic-api-key --value ([System.Net.NetworkCredential]::new('', `$k).Password) --output none"
}
