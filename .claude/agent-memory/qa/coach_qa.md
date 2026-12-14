---
name: coach-qa
description: S3.3 coach question QA notes: coverage map and known behaviours
metadata:
  type: project
---

- Rules in Quests/Validation/Rules/CoachQuestion*.cs; unit tests CoachQuestionRuleTests + CoachFallbackTests; integration fallback coverage in AssignmentEndpointTests, ApprovalEndpointTests, QuestReviewEndpointTests plus QA CoachQuestionFallbackQaTests (v1 review, v1 library copy in review/approvals/player, blank stored v2 via jsonb_set).
- "address" is a whole-word personal-detail term, so "How would you address a customer?" is rejected (cautious by design, pinned by a test). A retry rewrites it.
- No-new-AI-path guard: Ai/NoNewAiCallPathTests (source scan: only generator + safety reviewer use AnthropicStructuredCaller; no ICoach). Safety reviewer stays v2, generator v3 (AnthropicAdaptersTests asserts the logged versions).
- Raw string SQL with jsonb paths: avoid $""" interpolation (braces clash); concatenate the id.
- e2e read-aloud: s3.3-coach-read-aloud.spec.ts stubs speechSynthesis and checks the last utterance ends with the card's question.
