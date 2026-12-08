# D-010 spike: LLM provider for the Quest generator

| | |
| --- | --- |
| Decision | [D-010](../../decisions/D-010-llm-provider.md) (Proposed) |
| Options compared | (a) Anthropic API (Claude) · (b) Azure OpenAI · and a variant found on the way: (c) Claude through Microsoft Foundry |
| Code | [`backend/spikes/D010.ProviderSpike`](../../../backend/spikes/D010.ProviderSpike/README.md) (throwaway, not in the solution) |
| Status | Desk research done 2026-12-08. Ntsika chose to run Claude only (Azure OpenAI not measured). Measured results: pending the run. |

Facts are marked with a source. Estimates and judgements say so.

## 1. Desk research (2026-12-08)

### Models in scope

| Tier | Claude | Azure OpenAI | List price, USD per 1M tokens in / out |
| --- | --- | --- | --- |
| Main | Claude Sonnet 5.5 (`claude-sonnet-5-5`) | GPT-6 Sol | 2 / 10 both |
| Top | Claude Opus 5.5 (`claude-opus-5-5`) | GPT-6 Astra (not run: 10 / 50) | Opus 4 / 20 |
| Cheap | Claude Haiku 5.5 (`claude-haiku-5-5`) | GPT-6 Luna | 0.10 / 0.50 both |

Sources: Anthropic model table (claude-api reference, cached 2026-11-03); [GPT-6 Astra, Sol and Luna in Foundry](https://azure.microsoft.com/en-us/blog/gpt-6-astra-sol-and-luna-for-production-agents-in-microsoft-foundry/) (2026-09-22; Global Standard prices; US Data Zone +10%).

### Criteria

| Criterion | (a) Anthropic API | (b) Azure OpenAI | (c) Claude on Foundry |
| --- | --- | --- | --- |
| Structured output | JSON-schema output (`output_config.format`), strict; supports `enum`/`const`, needs `additionalProperties:false` (our schema already has it) | JSON-schema `response_format` with `strict: true`; same schema works once `const` is written as a one-value `enum` | Same as (a) |
| Rules beyond the schema (allowlist, minutes, reading level, language) | **Measured by the spike** | **Measured by the spike** | Same model as (a) |
| isiXhosa quality | **Needs a fluent human reader** (blind sheet in the spike output). The validator's function-word check is only a proxy. | Same | Same as (a) |
| Cost per Quest (estimate) | ~2.5k tokens in, ~2.5k out → Sonnet ≈ US$0.03, Opus ≈ $0.06, Haiku ≈ $0.002 per attempt. **Spike measures the real figure incl. retries.** | Sol ≈ $0.03, Luna ≈ $0.002 per attempt (same list prices) | Anthropic list prices, billed through Azure |
| Training on our data | No: Commercial Terms bar training on customer content | No: not shared with OpenAI, not used for training ([Microsoft data privacy](https://learn.microsoft.com/en-us/azure/foundry/responsible-ai/openai/data-privacy)) | Anthropic is the processor ([Azure blog](https://azure.microsoft.com/en-us/blog/claude-in-microsoft-foundry-is-now-generally-available/)) |
| Retention | Deleted within 30 days; up to 2 years if flagged for a Usage Policy breach; zero retention by agreement ([Anthropic privacy](https://privacy.claude.com/en/articles/7996866-how-long-do-you-store-commercial-api-data)) | Stateless for chat; flagged content may be stored for abuse review; opt-out ("modified abuse monitoring") by application, being phased out for models released after 2026-11-01 (same source) | ZDR available ([Azure blog](https://azure.microsoft.com/en-us/blog/claude-in-microsoft-foundry-is-now-generally-available/)) |
| Products serving minors | Allowed with safeguards: age-appropriate technical measures, legal compliance stated publicly, AI disclosure; Anthropic audits ([guidelines](https://support.claude.com/en/articles/9307344-responsible-use-of-anthropic-s-models-guidelines-for-organizations-serving-minors)) | Microsoft DPA governs ([data privacy](https://learn.microsoft.com/en-us/azure/foundry/responsible-ai/openai/data-privacy)). OpenAI's own under-18 guidance (ZDR for under-13 personal data) is written for the OpenAI API; it does not say it covers Azure ([OpenAI](https://developers.openai.com/api/docs/guides/safety-checks/under-18-api-guidance)) | Anthropic's usage rules still apply |
| Where it runs | Anthropic's infrastructure (US by default) | Global Standard: any Azure region. No Africa data zone; in-region (Standard) chat in South Africa North only for gpt-4o 2024-05-13 PTU, retiring 2026-12-09 ([2nth.ai](https://know.2nth.ai/sa-llm-residency-validation), verified 2026-10-11). Sources disagree on whether SA North lists GPT-6 at all; the setup script checks. | Global or US data zone only |
| Azure fit | API key in Key Vault → Container Apps secret. Separate USD bill. No managed identity. | Native: Bicep resource, managed identity from Container Apps (no key at all), Azure bill, Azure Monitor | Entra ID auth, Azure bill. Not sold on free-trial, sponsored or credit subscriptions ([ChatForest](https://chatforest.com/builders-log/claude-microsoft-foundry-enterprise-billing-macc-entra-two-tier-guide/)); plain pay-as-you-go not confirmed |

### What matters less than it looks

The generator never needs the child's personal data. A Quest request is interests, language, sessions and age band
(domain rule 6). So "children's data" exposure to the provider is small with either option, as long as:
- prompts never include the child's name or other identifiers (S0.3 rule, enforced in code);
- the free-text "something I noticed" interest is screened for personal details before it is sent (S2.1).

POPIA residency for real child data is a production decision either way: neither option keeps inference in South Africa today.

## 2. Spike method

- 8 fixed requests (`requests.json`): the same 4 interest sets in English and isiXhosa, 4–6 sessions of 30–45 minutes, one "something I noticed".
- Same system prompt (v0, built from the validator's own word lists) and the same JSON schema for every model.
- Each answer goes through the real S0.2 `QuestValidator`; failures are fed back for up to 3 attempts (D-005).
- Effort `medium` for every model (Claude `output_config.effort`, OpenAI `reasoning_effort`).
- Logged per call: tokens, list-price cost, latency (last HTTP attempt only).
- isiXhosa Quests are written to a blind sheet (`xh-blind/`) for a fluent reader to score 1–5.
- Not covered: the safety-review call, prompt tuning, more than 8 requests (S0.4 runs ~20 with ratings).

## 3. Results

_Pending the run._
