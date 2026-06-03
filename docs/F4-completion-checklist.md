# F4 — Multi-segmento + IA narrativa (checklist 100%)

- [x] Scoring por segmento (Consumer, SME, Corporate) + modelos aprovados no registry
- [x] `SegmentAwareScoringEngine` + perfis/challenger por segmento
- [x] `INarrativeWriter` separado de `IScoringEngine` (testes de arquitetura)
- [x] `GuardedNarrativeWriter` + `NumericNarrativeGroundingChecker` (sem números inventados)
- [x] Ollama on-premise (`OllamaNarrativeLlmClient`) com fallback determinístico
- [x] Narrativa só persistida com `NarrativeGrounded = true` (`NarrativeCompliancePolicy`)
- [x] Auditoria `NARRATIVE_GROUNDING_FAILED` quando LLM falha grounding
- [x] Open banking (Yapily stub/HTTP) — Consumer e SME; rendimento na solvabilidade
- [x] Pipeline: COLLECT → providers → SCORE → NARRATIVE → PACKAGE
- [x] UI: dossier/narrativa em pedidos (`NarrativeGrounded`)
- [x] Testes: `MultiSegmentScoringTests`, `NarrativeGroundingTests`, `OpenBankingPipelineTests`, `F4CompletionTests`
- [x] Política: `NarrativeCompliancePolicy`, ADR-001

**F4: 100%** no repositório (Ollama produção = servidor GPU interno do banco).
