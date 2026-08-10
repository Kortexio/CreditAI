# Model Risk Management Policy — CreditAI

## Scope

Credit scoring models (PD, score, risk class) for individuals and companies. LLM only for narrative — never for score or decision.

## Lifecycle

1. **Draft** — registration with model card (`ml/model_cards/{version}.md`), metrics and fairness
2. **Backtest** — mandatory PASS (AUC, Gini, Brier, calibration)
3. **Independent validation** — `IndependentValidatedBy` ≠ creator
4. **Approval** — `ModelPromotionGate` gate + CI `CreditAI.MrmGate`
5. **Production** — ONNX inference or versioned deterministic scorecard
6. **Monitoring** — PSI drift, shadow challenger, post-origination EWI

## Promotion gates (code)

Configuration: `ModelPromotion` in appsettings. Implementation: `ModelPromotionGate`.

## Responsibilities

| Role | Function |
|-------|--------|
| Model development | `ml/training`, ONNX export |
| Independent validator | `ml/validation/independent_validation.py` |
| Risk Validator | Approval in registry (UI `/models`) |
| CRO / Supervisor | Override and audit |

## Retention

Model cards and backtest reports: minimum 5 years aligned with prudential obligations.
