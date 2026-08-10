# ONNX Artifacts

`{modelVersion}.onnx` files consumed by `OnnxScoringService` (`Scoring:Onnx:ArtifactsDirectory`).

Generate locally:

```bash
pip install numpy scikit-learn skl2onnx onnx
python tools/export_scorecard_onnx.py --output artifacts/onnx
```

Production versions: `consumer-v1.0.0`, `sme-v1.0.0`, `corporate-v1.0.0`.

The `.onnx` files can be in `.gitignore`; in CI/dev use `UseSimulatorWhenArtifactMissing=true` if the file doesn't exist.
