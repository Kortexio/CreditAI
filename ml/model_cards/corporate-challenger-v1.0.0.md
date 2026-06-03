# Model Card — corporate-challenger-v1.0.0

## Objetivo
Scorecard PD 12m para credito — segmento: Corporate (challenger). Inferencia ONNX opcional em `artifacts/onnx/corporate-challenger-v1.0.0.onnx`.

## Metricas
| Metrica | Valor | Limiar gate |
|---------|-------|-------------|
| AUC | 0.78 | >= 0.70 |
| Gini | 0.56 | >= 0.40 |
| Brier | 0.12 | <= 0.25 |
| PSI | 0.08 | <= 0.25 |

## Fairness
DI ratio <= 1.25 (ml/validation/fairness_check.py). Resultado: **PASS**.

## Validacao independente
Validador: validator@creditai.local — aprovado para promocao MRM (gate + backtest PASS).
