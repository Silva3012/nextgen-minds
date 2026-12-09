# D-010 spike: create a throwaway Azure OpenAI (Foundry) resource with GPT-6 Sol and GPT-6 Luna deployments.
# Run in PowerShell after `az login`. Pay per token only (no monthly fee). Delete it after the spike:
#   az group delete -n rg-nextgenminds-spike --yes
param(
    [string]$Location = "southafricanorth",   # if a model is not offered here, re-run with -Location swedencentral
    [string]$ResourceGroup = "rg-nextgenminds-spike"
)
$ErrorActionPreference = "Stop"
$name = "aoai-ngm-spike-$(Get-Random -Maximum 99999)"

az group create -n $ResourceGroup -l $Location | Out-Null
az cognitiveservices account create -n $name -g $ResourceGroup -l $Location --kind AIServices --sku S0 --custom-domain $name --yes | Out-Null

$models = az cognitiveservices account list-models -n $name -g $ResourceGroup -o json | ConvertFrom-Json
foreach ($wanted in @("gpt-6-sol", "gpt-6-luna")) {
    $match = $models | Where-Object { $_.format -eq "OpenAI" -and $_.name -eq $wanted } | Sort-Object version -Descending | Select-Object -First 1
    if (-not $match) {
        Write-Warning "$wanted is not offered in $Location. GPT-6 models here:"
        $models | Where-Object { $_.name -like "gpt-6*" } | Select-Object name, version | Format-Table | Out-String | Write-Host
        continue
    }
    az cognitiveservices account deployment create -n $name -g $ResourceGroup `
        --deployment-name $wanted --model-name $match.name --model-version $match.version --model-format OpenAI `
        --sku-name GlobalStandard --sku-capacity 50 | Out-Null
    Write-Host "Deployed $wanted ($($match.version))"
}

$key = az cognitiveservices account keys list -n $name -g $ResourceGroup --query key1 -o tsv
$env:AZURE_OPENAI_ENDPOINT = "https://$name.openai.azure.com/"
$env:AZURE_OPENAI_API_KEY = $key
Write-Host "Set AZURE_OPENAI_ENDPOINT=$($env:AZURE_OPENAI_ENDPOINT) and AZURE_OPENAI_API_KEY for this PowerShell window."
