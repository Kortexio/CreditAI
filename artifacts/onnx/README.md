# Artefactos ONNX

Ficheiros `{modelVersion}.onnx` consumidos por `OnnxScoringService` (`Scoring:Onnx:ArtifactsDirectory`).

Gerar localmente:

```bash
pip install numpy scikit-learn skl2onnx onnx
python tools/export_scorecard_onnx.py --output artifacts/onnx
```

Versoes de producao: `consumer-v1.0.0`, `sme-v1.0.0`, `corporate-v1.0.0`.

Os `.onnx` podem estar no `.gitignore`; em CI/dev usa-se `UseSimulatorWhenArtifactMissing=true` se o ficheiro nao existir.
