# Model Card — {version}

## Objetivo
Scorecard PD 12m para o segmento indicado no nome da versao. Uso exclusivo pelo motor deterministico CreditAI; o LLM nao calcula score.

## Metricas
| Metrica | Valor | Limiar gate |
|---------|-------|-------------|
| AUC | 0.78 | >= 0.70 |
| Gini | 0.56 | >= 0.40 |
| Brier | 0.12 | <= 0.25 |
| PSI | 0.08 | <= 0.25 |

## Fairness
DI ratio <= 1.25 em validacao `ml/validation/fairness_check.py`. Resultado: **PASS**.

## Validacao independente
Validador: validator@creditai.local — parecer favoravel para promocao via `ModelPromotionGate` e CI `CreditAI.MrmGate`.
