# NextGenMinds.GenerateQuest

Runs the Quest generation pipeline once from the command line: generate, validate (retrying with the reasons),
then safety-review. It prints the Quest as JSON and a table of every AI call (purpose, prompt version, model,
tokens, cost, latency, outcome). It makes real, billed calls to the Anthropic API, so it needs a key.

## Set the API key (once)

The key lives in user-secrets on your machine, never in a file in the repo. In PowerShell, from the repo root:

```powershell
dotnet user-secrets set "Ai:Anthropic:ApiKey" "<your key>" --project backend/tools/NextGenMinds.GenerateQuest
```

Or set the environment variable for the current PowerShell window:

```powershell
$env:Ai__Anthropic__ApiKey = "<your key>"
```

## Run it

```powershell
dotnet run --project backend/tools/NextGenMinds.GenerateQuest -- --interests "football,music" --sessions 6 --minutes 45
```

| Argument | Meaning |
| --- | --- |
| `--interests` | Comma-separated topics the child likes |
| `--sessions` | How many sessions the Quest should fit in |
| `--minutes` | Minutes in one session |

Exit code: `0` a safe, valid Quest; `1` no Quest (the failure code and reasons are printed); `2` bad arguments.

## Change the model or prices

Defaults are in `backend/src/NextGenMinds.Api/appsettings.json` under `Ai:Anthropic` (Haiku 5.5). To try Sonnet
without a code change, override the model and its prices for one run:

```powershell
$env:Ai__Anthropic__Model = "claude-sonnet-5-5"
```

Also set `Ai__Anthropic__InputPricePerMillionTokensUsd` and `Ai__Anthropic__OutputPricePerMillionTokensUsd` to Sonnet's
prices, or the cost column will use Haiku's.
