# Run log — S0.1b Staging deploy

> Append-only, newest at the bottom. One entry per step: handoff, QA report, review verdict, decision raised, PR, merge.
> Paste agent outputs in full under their entry; keep the Orchestrator's own notes to one or two lines.

Entry format:

```
## <YYYY-MM-DD HH:MM> — <event>
<one-line summary; link any decision raised: ../../decisions/D-0xx-<name>.md>
<pasted handoff / report / verdict>
```

---

## 2026-12-04 15:35 — Slice started
Ntsika approved starting S0.1b (phone-only setup via Azure Cloud Shell). Raised [D-016](../../decisions/D-016-staging-hosting.md) (Proposed) with cost estimate; building on its recommended option meanwhile.

## 2026-12-04 15:26 — D-016 accepted
Ntsika picked the recommended option on the decision card: South Africa North, public GHCR images.

## 2026-12-04 15:50 — Backend handoff
Infra, Dockerfiles, deploy workflow and phone setup script done; offline checks clean; live Azure unverifiable here.
```
HANDOFF feature/s0.1b-staging-deploy — backend
Status: done (live Azure deploy unverifiable from here)
What changed:
- infra/setup-azure.sh: idempotent Cloud Shell script: providers, B1ms availability warning, RG, Key Vault
  kv-ngm-stg-<6 hex of sha256(subscription id)> (access policies, template deployment) with a generated
  postgres-admin-password (never printed), app registration + SP + federated credential github-staging
  (repo:Silva3012/nextgen-minds:environment:staging), Contributor on the RG only; prints 3 values.
- infra/main.bicep + modules/database.bicep + modules/apps.bicep: Log Analytics (0.15 GB/day cap), App Insights,
  Storage, PG17 B1ms 32 GB (TLS required, Azure-services rule, db nextgenminds), Container Apps env, api (internal)
  and web (external), both 0→1. Password via keyVault.getSecret into @secure() module params.
- backend/Dockerfile (+ root .dockerignore, repo-root build context), frontend/Dockerfile (+ .dockerignore),
  output: "standalone".
- .github/workflows/deploy-staging.yml: images → GHCR (SHA tags), anonymous-pull check with fix instructions,
  deploy (environment staging, OIDC), smoke test / and /api/health for up to 3 min, URL in job summary.
- infra/README.md: phone steps, costs, stop/start, delete.
Tests: dotnet build 0 warnings; dotnet test 3 unit + 5 integration pass; dotnet format clean; frontend format,
lint, typecheck, test, build pass. bicep build + lint (0.49.2) clean; shellcheck + bash -n clean; actionlint clean.
Docker: both images built; postgres:17 + api + web on one network: /api/health via web → 200 Healthy/Healthy; / → 200;
both containers non-root.
Notes: API build context is the repo root (root .editorconfig needed for analyzers). One bicep linter suppression
(use-secure-value-for-secure-inputs) on the connection-string secret built from a @secure() param.
Unverified: anything in Azure (az flags, ARM API versions at deploy time, getSecret access, app-name DNS, cold start).
Decisions needed: none (D-016 now Accepted).
```

## 2026-12-04 16:00 — QA: PASS (Orchestrator)
This slice has no app code or tests to add, and the backend handoff already ran the full container check (postgres + API + web).
The Orchestrator did QA by reading the script, Bicep and workflow against each criterion instead of a separate QA run.
```
QA feature/s0.1b-staging-deploy
Verdict: PASS
Criteria:
1 setup script → pass: read line by line; each create guarded by an existence check; password never echoed;
  Contributor scoped to the RG id; prints exactly 3 values. shellcheck + bash -n clean. Live az run: unverified.
2 Bicep → pass: every resource and SKU as briefed; getSecret into @secure() module params; bicep build + lint clean.
3 API Dockerfile → pass: non-root (uid 1654), 8080, /health 200 Healthy against postgres:17.
4 Web Dockerfile → pass: standalone, non-root, / 200, /api/health proxied to the API container.
5 Workflow → pass: actionlint clean; OIDC via environment staging; GHCR anonymous-pull check; smoke test. Live run: unverified.
6 README → pass after one fix: download the script then run it (a piped `curl | bash` lets any command that reads stdin
  eat the rest of the script); the environment step dropped because GitHub creates it on first use.
7 No NuGet/npm added; dotnet build/test/format and frontend checks green (backend handoff).
Domain rules checked: 5/6 (no child data involved); secrets not logged or printed.
Results: as above. Defects: none open.
```

## 2026-12-04 16:10 — Review round 1: CHANGES REQUESTED
1 blocking: the GHCR visibility check used `curl -f`, so a private package (token endpoint 403) ended the step with a bare
curl error before the make-it-public message. Fixed by the Orchestrator (one-line workflow change, tested with
`bash -eo pipefail` against a missing package: reaches the message, checks both packages).
Non-blocking items also taken: Key Vault soft-delete recovery on re-run; real error shown when the role assignment
fails; password written via a 600 temp file instead of the command line; PostgreSQL API 2025-08-01 for version 17;
unused App Insights env var removed; README lines on restricting the `staging` environment to `develop` and starting
a stopped DB before merging. Left for later: `SSL Mode=VerifyFull` and a least-privilege DB role (S1.1),
excluding `appsettings.Development.json` from the image (local-only password, not loaded in Staging).
Note: earlier RUN_LOG times were approximate and out of order; left as written (append-only).

## 2026-12-04 16:20 — Review round 2: APPROVE
Round-1 fix confirmed. Took one optional tidy-up (trap removes the temp password file on failure). Second note
(recover goes to the original resource group if `RG=` is overridden) left as an edge case.

## 2026-12-04 16:25 — PR opened
[PR #5](https://github.com/Silva3012/nextgen-minds/pull/5) into develop.

## 2026-12-04 16:15 — Setup script fix from Ntsika's first run
Cloud Shell failed at Key Vault create: "Timeout waiting for token from portal. Audience: https://graph.microsoft.com/" (the CLI looks up the signed-in user in Graph). Script now checks the Graph token first and prints the az logout / az login --scope fix before creating anything; Key Vault created with --no-self-perms and the user policy set from that id.

## 2026-12-08 13:40 — PowerShell setup script
Ntsika is on Windows now. Added `infra/setup-azure.ps1` (same steps, same Key Vault name, Graph check first, re-runnable). Tested with pwsh 7.5 on Linux against a mock `az`: full run, re-run (all "already exists"), and the Graph-failure path (exits before creating anything). Not tested on Windows PowerShell 5.1 or real Azure.

## 2026-12-08 14:15 — First staging deploy: two failures
1. Web image push got `denied` from GHCR on the first run (API pushed fine, new packages created back to back). One re-run of failed jobs pushed both and the public check passed.
2. Azure login failed: AADSTS700213, GitHub sent the id-based OIDC subject `repo:Silva3012@111587675/nextgen-minds@1483557480:environment:staging`, not the name-based one the script registered. Fix on `fix/oidc-subject`: both setup scripts now register both subjects (`github-staging`, `github-staging-ids`).

## 2026-12-08 14:30 — Deploy: RegionalAllocationFailed for PostgreSQL B1ms in South Africa North
OIDC fix worked (login passed). Bicep failed creating the server: "We do not have sufficient capacity for the requested compute size in this region". Added (on fix/oidc-subject, PR 7) manual-run inputs for the PostgreSQL zone and a Standard_B1s fallback; later runs keep the existing server size and zone. Region unchanged (D-016).

## 2026-12-08 14:55 — No PostgreSQL capacity in South Africa North
Manual runs: B1ms zone 1, 2, 3 → RegionalAllocationFailed; B1s → SkuNotAvailable. Raised [D-018](../../decisions/D-018-staging-database-region.md) (Proposed); built the recommended option (database in North Europe) on `fix/postgres-region`.

## 2026-12-08 15:05 — North Europe deploy blocked by the failed SA server name
`InvalidResourceLocation`: the failed SA North attempts left `pg-ngm-staging-4zio7rrflmvmw` registered in southafricanorth, so that name cannot be used in northeurope. Server name now includes the region (`uniqueString(rg id, region)`).

## 2026-12-08 15:25 — Done
PRs #7 (OIDC subject), #8 (zone/size inputs), #9 (DB in North Europe, D-018), #10 (DB name per region) merged. Automatic deploy from develop green: / 200, API and database Healthy. Staging: https://ca-ngm-web-staging.blacktree-4019bbac.southafricanorth.azurecontainerapps.io
