# D-010 provider spike (throwaway)

Generates the same 8 Quests (4 English, 4 isiXhosa) with each model in `providers.json`, validates every
answer with the real S0.2 `QuestValidator`, retries up to 3 times with the rule failures, and writes a report.
It is not in `NextGenMinds.slnx`, so CI does not build it. No new packages: both APIs are called with `HttpClient`.

## Run it (PowerShell, from the repo root)

```powershell
git fetch origin; git checkout claude/project-thread-1cav86; git pull

# 1. Claude: an API key from https://console.anthropic.com (Settings > API keys). About US$5 credit is plenty.
$env:ANTHROPIC_API_KEY = "sk-ant-..."

# 2. Azure OpenAI: creates a throwaway resource + GPT-6 Sol / Luna deployments and sets the two env vars.
az login
./backend/spikes/D010.ProviderSpike/setup-azure-openai.ps1

# 3. Run (5–10 minutes). Providers without credentials are skipped.
dotnet run --project backend/spikes/D010.ProviderSpike

# 4. Share the results folder (no keys are written to it).
git add backend/spikes/D010.ProviderSpike/results
git commit -m "chore: add D-010 spike results"
git push

# 5. Clean up Azure.
az group delete -n rg-nextgenminds-spike --yes --no-wait
```

Options: `--dry-run` (fake provider, checks the harness), `--only sonnet` (one provider), `--requests en-1,xh-1`.

## Output (`results/<time>/`)

- `report.md`: pass rates (first try and within 3), en vs xh, cost per request, tokens, latency, rule failures.
- `quests/<provider>/<id>.md|json`: every final Quest, readable.
- `xh-blind/`: the isiXhosa Quests under codes X01… with `ratings.csv` for a fluent reader. `xh-blind-key.csv` says which model wrote which; don't open it until the ratings are done.
