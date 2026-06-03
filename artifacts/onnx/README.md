# Artefactos ONNX (scoring)

Coloque aqui os modelos exportados do Azure ML, um ficheiro por versão:

- `consumer-v1.0.0.onnx`
- `sme-v1.0.0.onnx`
- `corporate-v1.0.0.onnx`

Entrada esperada: tensor `feature_vector` com shape `[1, 5]` na ordem:

`debt_ratio`, `income_stability`, `external_incidents_12m`, `leverage_ratio`, `sector_risk`

Saída: tensor escalar com PD 12 meses (0–1).

Ative em `Scoring:Onnx:Enabled=true`. Sem ficheiro, o motor usa o scorecard determinístico (ou simulador em dev com `UseSimulatorWhenArtifactMissing=true`).
