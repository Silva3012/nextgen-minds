# D-010 — LLM provider

**Status:** Accepted · **Date:** 2026-11-24 · **Decided:** 2026-12-09
**Context:** Needed for M0-06. Provider sits behind `IQuestGenerator` / `ISafetyReviewer`, so it can be swapped later.
**Options:** (a) Anthropic API (b) Azure OpenAI (c) other.
**Criteria:** structured output support, cost per Quest, data handling terms for children's data, Azure fit.
**Evidence:** [spike findings](../spikes/d010-llm-provider/findings.md) (desk research 2026-12-08; measured run pending). Option (c) found on the way: Claude through Microsoft Foundry.
**Decision:** Accepted by Ntsika on 2026-12-09: **(a) Anthropic API, with Claude Haiku 5.5 (`claude-haiku-5-5`) as the default model** for Quest generation and safety review.
**Why:** In the spike all three Claude models met the Quest rules within 3 attempts; Haiku did so at about US$0.003 (≈R0.06) per Quest, against ≈R1 for Sonnet 5.5 and ≈R2.20 for Opus 5.5. Cost matters for a South African family product. Ntsika ran Claude only; Azure OpenAI was not measured.
**Consequences:** S0.3 builds `IQuestGenerator` / `ISafetyReviewer` on the Messages API with JSON-schema structured output. The model id is configuration, so a move to Sonnet 5.5 (if S0.4's human ratings miss the bar) needs no code change. The API key lives in user-secrets locally and in Key Vault on Azure (Container Apps secret reference). Prompts never include a child's name or other identifiers. Calls use a 10-minute client timeout, and a timeout counts as a failed attempt. Revisit before production for data residency (POPIA) and for Claude through Microsoft Foundry (Azure billing, Entra sign-in).

[All decisions](README.md)
