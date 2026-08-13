# DPIA — AI-Assisted Credit Scoring (CreditAI)

**Status:** Draft for DPO review | **System:** CreditAI (high-risk EU AI Act Annex III §5(b))

## Purpose

Creditworthiness and credit risk assessment with final human decision; deterministic scoring; optional grounded LLM narrative.

## Legal basis

- Art. 6(1)(b) — contract / pre-contractual measures
- Art. 6(1)(c) — legal obligations (AML, solvency, CRC)
- Consents recorded at intake (`CONSENT_RECORDED`)

## Art. 22

Meaningful human review for consumer applications with adverse decision or PD above risk appetite; `ReviewDurationMs` audited.

## Data minimization

Features documented in model card; no GDPR (RGPD) Art. 9 special categories; fairness test in `ml/validation/fairness_check.py`.

## Sub-processors

Configurable providers (Yapily, Orbis, etc.); on-premise OpenAI-compatible LLM (`Llm:*` / optional ContextMemory) — no cloud generative SaaS by default in production.

## Risks and mitigations

| Risk | Mitigation |
|-------|-----------|
| Unlawful automated decision | Art. 22 gate + human review queue |
| Discriminatory bias | Fairness gate + monitoring |
| Model failure | MRM, challenger, PSI drift |
| Data breach | Tenant RLS, append-only audit |
