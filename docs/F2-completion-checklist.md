# F2 — Model Risk Management (100% Checklist)

- [x] `ModelRegistryService` + states Draft / Approved / Retired
- [x] `ModelPromotionGate` — AUC, Gini, Brier, PSI, fairness, backtest PASS, independent validation
- [x] `ModelCardValidator` + versioned model cards in `ml/model_cards/{version}.md` (`repo://`)
- [x] `DevelopmentModelRegistrySeeder` with `repo://` URIs
- [x] Backtesting + challenger + drift (`ModelBacktestingService`, `ModelDriftMonitor`)
- [x] ONNX (`OnnxScoringService`) + export `tools/export_scorecard_onnx.py` + `artifacts/onnx/`
- [x] ML pipeline: `ml/training/`, `ml/validation/fairness_check.py`
- [x] CI gate: `tools/CreditAI.MrmGate` + step in `infra/azure-pipelines.yml`
- [x] Documentation: `docs/compliance/model-risk-policy.md`, DPIA, ROPA
- [x] Tests: `F2CompletionTests`, `ModelCardValidatorTests`, `ModelPromotionGateTests`, existing registry/drift/onnx

**F2: 100%** in repository (production ONNX deployment = artifact generated in release pipeline).
