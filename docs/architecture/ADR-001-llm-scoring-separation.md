# ADR-001 — LLM ↔ Scoring Engine Separation

**Status:** Accepted

## Context

Regulation (Art. 22 GDPR, AI Act high risk) requires a validatable statistical model for PD/score; generative LLM is not validatable as a decision engine.

## Decision

- `IScoringEngine` / ONNX / scorecard calculate numbers
- `INarrativeWriter` only writes text from fixed numbers
- `INarrativeWriter` does not depend on `IScoringEngine` (architecture test)

## Consequences

Grounding check mandatory; narrative failure does not block decision (structured reason codes remain).
