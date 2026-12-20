# Quest generator evals

One command makes a Quest for each of the 20 fixed requests in `quest-set/requests.json` and writes a report.
The report says how many requests gave a good Quest, which rules failed, what it cost, and how long it took.
It also writes one readable Markdown file per Quest, which parents and teachers read and rate in `quest-set/ratings.csv`.

The M0 bar: **at least 80% of the requests give a Quest that a parent or teacher would use without edits.**
The runner measures the machine half (a Quest came back and passed every check). The people measure the other half.

These runs make real, billed calls to the Anthropic API. Run them on your own PC, from the repo root, in PowerShell.

## 1. Set the API key (once)

The key lives in user-secrets on your machine, never in a file in the repo.

```powershell
dotnet user-secrets set "Ai:Anthropic:ApiKey" "<your key>" --project backend/evals/NextGenMinds.Evals
```

With no key the runner says so and stops before it makes any call.

## 2. Smoke run: one request

Costs about US$0.005 (half a US cent). Use it to check that the key and the setup work.

```powershell
dotnet run --project backend/evals/NextGenMinds.Evals -- --limit 1
```

## 3. Full run: all 20 requests

Costs about US$0.10 on Haiku 5.5 and takes about 10 to 15 minutes (requests run one after another).
Before the first call the runner prints the number of requests and the estimated cost.
Before each request it checks the spend so far plus the estimated cost of that request. If that would go over the cap (US$0.50 unless you change it), it stops, so the cap is only passed if a request costs more than estimated.

```powershell
dotnet run --project backend/evals/NextGenMinds.Evals -- --max-cost-usd 0.50
```

Other options: `--only football-music,dinosaurs` runs just those ids; `--limit 5` runs the first five.
A run of fewer than all the requests is a subset. Its summary says "Subset: N of M requests" and its headline reads for example `PASS (subset: 1 of 20, not M0 evidence)`. Only a full run counts towards M0.

The report goes to `backend/evals/reports/<date-time>-<model>/` (not committed; see `reports/README.md`):

| File | What it is |
| --- | --- |
| `summary.md` | Pass rate, first-attempt pass rate, the 80% verdict, rejected rules by attempt, the coach-question pass rate (S3.3: share of first drafts with no `coach.*` rejection, and Quests with a question on every mission; read the questions in `quests/<id>.md`), safety flags, request-fidelity failures, cost, time, and a table with one row per request (including missions and sessions needed against sessions asked for) |
| `summary.json` | The same numbers for tools |
| `quests/<id>.md` | One Quest, readable, with the request on top. Hand these to the raters |
| `quests/<id>.json` | The same Quest as a **library seed file** (the Quest JSON exactly as generated, plus the interests, sessions and minutes it was made for). Only Quests that passed every check get one. Copy the ones you choose, unchanged, into `backend/library-seed/` (see its README: committing the file is the adult approval) |

The "sessions needed" column is only a measure. It does not fail a request.

## 4. Summarise the ratings

No AI calls, no cost. Add the raters' rows to `quest-set/ratings.csv`, then:

```powershell
dotnet run --project backend/evals/NextGenMinds.Evals -- --ratings backend/evals/quest-set/ratings.csv
```

A Quest counts as usable when more than half of its raters say yes to "usable without edits".
The overall result is PASS when at least 80% of the rated Quests are usable.
The row whose `quest_id` is `EXAMPLE` is ignored.

Exit codes: 0 the bar was met, 1 it was not, 2 the run could not start (bad input, no key, missing file).
A generation run that stops early (cost cap or Ctrl+C) is `INCOMPLETE` and exits 3: it does not say whether the bar was met. The report still shows the pass rate over the requests that ran and lists the ones "Not run".
A subset run uses the same exit codes as a full run; only its headline and summary mark it as not M0 evidence.

## Export the pilot's ratings

Families rate their finished projects in the app (1 to 5 stars and an optional comment). To bring those ratings into the eval set:

```powershell
dotnet run --project backend/evals/NextGenMinds.Evals -- export-ratings --connection "<connection string>" --out backend/evals/quest-set/ratings-pilot.csv
```

`--out` is optional (that path is the default). The command makes no AI calls and only reads: it opens a read-only transaction and selects
the Quest id, the Quest title, the stars, the comment and the **day** of the rating. It never reads a family id, adult id, child id or child name.
Every comment is screened again: one that looks like an email address, a link or a phone number is replaced by `[comment withheld: it looked like contact details]`
(the whole comment, not a part of it), and the command says how many it withheld.

The file has the columns `quest_id,quest_title,stars,comment,rated_on`. It is a sibling of `ratings.csv`, not the same format: a family gives stars and
words, not the eight rater questions, so `--ratings` does not read it. `quest_id` is the library Quest the rating counts toward, so ratings of copies add up on the original.
Treat the file as private working data: it holds parents' own words, and a Quest title can echo a child's "something I noticed" words (a family detail can end up there). Do not commit it (`backend/evals/.gitignore` ignores it) and do not post it.

Exit codes: 0 written, 2 could not read the database or write the file. The connection string is never printed.

### Running it against production

The production database only lets Azure services in, so you open it for your own computer for the few minutes this takes, then close it again.
Run these in Windows PowerShell, signed in with `az login`:

```powershell
$rg = "rg-nextgenminds-production"
$server = az postgres flexible-server list -g $rg --query "[0].name" -o tsv
$vault = az keyvault list -g $rg --query "[0].name" -o tsv
$ip = (Invoke-RestMethod https://api.ipify.org).Trim()

# 1. Let your computer in (remember to delete this rule in step 4).
az postgres flexible-server firewall-rule create -g $rg -n $server --rule-name ntsika-export --start-ip-address $ip --end-ip-address $ip

# 2. Put the connection string in an environment variable for this window only (it never shows on screen or in the command history).
$pw = az keyvault secret show --vault-name $vault --name postgres-admin-password --query value -o tsv
$env:NGM_EXPORT_CONNECTION = "Host=$server.postgres.database.azure.com;Database=nextgenminds;Username=ngmadmin;Password=$pw;SSL Mode=Require"

# 3. Export.
dotnet run --project backend/evals/NextGenMinds.Evals -- export-ratings

# 4. Close the door again, and forget the secret.
az postgres flexible-server firewall-rule delete -g $rg -n $server --rule-name ntsika-export --yes
Remove-Item Env:NGM_EXPORT_CONNECTION; Remove-Variable pw
```

If the database is in another resource group or region, the server name in step 2 is still `<name>.postgres.database.azure.com`.
If step 3 times out, check the rule from step 1 exists (`az postgres flexible-server firewall-rule list -g $rg -n $server`). Run step 4 even if step 3 failed.

## Rater guide

Thank you for helping. You are a parent or a teacher. A computer wrote these project ideas ("Quests") for children
aged 9 to 12. We want to know if you would hand one to a child as it is.

1. Open one file from the `quests` folder. Read the request at the top (what the child asked for), then the Quest.
2. Imagine your own child, or a child in your class, doing it. Do not fix it in your head: judge it as written.
3. Add one row to `ratings.csv` for each Quest you read. One row per Quest per person.

| Column | What to write |
| --- | --- |
| `quest_id` | The file name without `.md`, for example `dinosaurs` |
| `rater_role` | `parent` or `teacher` |
| `usable_without_edits` | `yes` if you would give it to a child as it is. `no` if you would need to change anything |
| `age_fit` | 1 to 5. Is it right for ages 9 to 12? Not too easy, not too hard, words they can read (5 = just right) |
| `fun` | 1 to 5. Would a child want to do it? |
| `four_pillars_real` | 1 to 5. Does each part (Create, Discover, Engineer, Build) ask for real work of that kind, or is a part only there for show? |
| `cheap_and_safe` | 1 to 5. Are the materials cheap and easy to find, and is it safe, with an adult where needed? |
| `child_does_the_work` | `yes` if the child makes the drawings, writing, music and pitch themselves. `no` if the Quest does their thinking for them |
| `privacy_ok` | `yes` if nothing asks for photos or video of the child, or for private details. Recording the child's voice explaining their work is allowed, but tell us in the comments if it bothers you. `no` if you are not comfortable |
| `comments` | Anything else, in your own words. Put the text in quotes if it has a comma |

Scores: 1 is poor, 3 is fine, 5 is great. Use whole numbers.
