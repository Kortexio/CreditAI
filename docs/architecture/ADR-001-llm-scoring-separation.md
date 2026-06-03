# ADR-001 — Separação LLM ↔ motor de scoring

**Estado:** Aceite

## Contexto

Regulamentação (Art. 22 RGPD, AI Act alto risco) exige modelo estatístico validável para PD/score; LLM generativo não é validável como motor de decisão.

## Decisão

- `IScoringEngine` / ONNX / scorecard calculam números
- `INarrativeWriter` apenas redige texto a partir de números fixados
- `INarrativeWriter` não depende de `IScoringEngine` (teste de arquitetura)

## Consequências

Grounding check obrigatório; narrativa falha não bloqueia decisão (reason codes estruturados permanecem).
