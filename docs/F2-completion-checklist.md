# F2 — Model Risk Management (checklist 100%)

- [x] `ModelRegistryService` + estados Draft / Approved / Retired
- [x] `ModelPromotionGate` — AUC, Gini, Brier, PSI, fairness, backtest PASS, validacao independente
- [x] `ModelCardValidator` + model cards versionados em `ml/model_cards/{version}.md` (`repo://`)
- [x] `DevelopmentModelRegistrySeeder` com URIs `repo://`
- [x] Backtesting + challenger + drift (`ModelBacktestingService`, `ModelDriftMonitor`)
- [x] ONNX (`OnnxScoringService`) + export `tools/export_scorecard_onnx.py` + `artifacts/onnx/`
- [x] Pipeline ML: `ml/training/`, `ml/validation/fairness_check.py`
- [x] CI gate: `tools/CreditAI.MrmGate` + step no `infra/azure-pipelines.yml`
- [x] Documentacao: `docs/compliance/model-risk-policy.md`, DPIA, ROPA
- [x] Testes: `F2CompletionTests`, `ModelCardValidatorTests`, `ModelPromotionGateTests`, registry/drift/onnx existentes

**F2: 100%** no repositorio (deploy ONNX em producao = artefacto gerado no release pipeline).
