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
