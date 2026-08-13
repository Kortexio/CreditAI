# F4 — Multi-Segment + AI Narrative (100% Checklist)

- [x] Scoring by segment (Consumer, SME, Corporate) + approved models in registry
- [x] `SegmentAwareScoringEngine` + profiles/challenger per segment
- [x] `INarrativeWriter` separated from `IScoringEngine` (architecture tests)
- [x] `GuardedNarrativeWriter` + `NumericNarrativeGroundingChecker` (no invented numbers)
- [x] On-premise OpenAI-compatible LLM (`OpenAiCompatibleNarrativeLlmClient`) with deterministic fallback
- [x] Narrative only persisted with `NarrativeGrounded = true` (`NarrativeCompliancePolicy`)
- [x] `NARRATIVE_GROUNDING_FAILED` audit when LLM fails grounding
- [x] Open banking (Yapily stub/HTTP) — Consumer and SME; income in solvency
- [x] Pipeline: COLLECT → providers → SCORE → NARRATIVE → PACKAGE
- [x] UI: dossier/narrative in requests (`NarrativeGrounded`)
- [x] Tests: `MultiSegmentScoringTests`, `NarrativeGroundingTests`, `OpenBankingPipelineTests`, `F4CompletionTests`
- [x] Policy: `NarrativeCompliancePolicy`, ADR-001

**F4: 100%** in repository (production LLM = bank's internal OpenAI-compatible GPU / ContextMemory).
