# Política de Model Risk Management — CreditAI

## Âmbito

Modelos de scoring de crédito (PD, score, risk class) para pessoas singulares e empresas. LLM apenas para narrativa — nunca para score ou decisão.

## Ciclo de vida

1. **Draft** — registo com model card (`ml/model_cards/{version}.md`), métricas e fairness
2. **Backtest** — PASS obrigatório (AUC, Gini, Brier, calibração)
3. **Validação independente** — `IndependentValidatedBy` ≠ criador
4. **Aprovação** — gate `ModelPromotionGate` + CI `CreditAI.MrmGate`
5. **Produção** — inferência ONNX ou scorecard determinístico versionado
6. **Monitorização** — drift PSI, challenger em sombra, EWI pós-concessão

## Gates de promoção (código)

Configuração: `ModelPromotion` em appsettings. Implementação: `ModelPromotionGate`.

## Responsabilidades

| Papel | Função |
|-------|--------|
| Desenvolvimento modelo | `ml/training`, export ONNX |
| Validador independente | `ml/validation/independent_validation.py` |
| Risk Validator | Aprovação no registry (UI `/models`) |
| CRO / Supervisor | Override e auditoria |

## Retenção

Model cards e relatórios de backtest: mínimo 5 anos alinhado com obrigações prudenciais.
