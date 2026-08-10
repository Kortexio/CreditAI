# Model Card — corporate-challenger-v1.0.0

## Purpose
PD 12m challenger scorecard for credit — segment: Corporate. Shadow mode for validation. Optional ONNX inference at `artifacts/onnx/corporate-challenger-v1.0.0.onnx`.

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
Validator: validator@creditai.local — approved for shadow deployment (challenger mode).
