# Model Card — consumer-v3.0.0

## Purpose
PD 12m scorecard for credit — segment: Consumer (production). Optional ONNX inference at `artifacts/onnx/consumer-v3.0.0.onnx`.

## Metrics
| Metric | Value | Gate threshold |
|--------|-------|----------------|
| AUC | 0.78 | >= 0.70 |
| Gini | 0.56 | >= 0.40 |
| Brier | 0.12 | <= 0.25 |
| PSI | 0.08 | <= 0.25 |

## Fairness
DI ratio <= 1.25 (ml/validation/fairness_check.py). Result: **PASS**.

## Independent validation
Validator: validator@creditai.local — approved for MRM promotion (gate + backtest PASS).
