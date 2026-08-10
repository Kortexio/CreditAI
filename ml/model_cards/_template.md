# Model Card — {version}

## Purpose
PD 12m scorecard for the segment indicated in the version name. Exclusive use by the deterministic CreditAI engine; the LLM does not calculate score.

## Metrics
| Metric | Value | Gate threshold |
|--------|-------|----------------|
| AUC | 0.78 | >= 0.70 |
| Gini | 0.56 | >= 0.40 |
| Brier | 0.12 | <= 0.25 |
| PSI | 0.08 | <= 0.25 |

## Fairness
DI ratio <= 1.25 in validation `ml/validation/fairness_check.py`. Result: **PASS**.

## Independent validation
Validator: validator@creditai.local — favorable opinion for promotion via `ModelPromotionGate` and CI `CreditAI.MrmGate`.
