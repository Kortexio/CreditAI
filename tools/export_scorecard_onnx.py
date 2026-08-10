#!/usr/bin/env python3
"""
Gera modelos ONNX minimalistas para CreditAI (ONNX integration path).
Requer: pip install numpy scikit-learn skl2onnx onnx

Uso:
  python tools/export_scorecard_onnx.py
  python tools/export_scorecard_onnx.py --output artifacts/onnx
"""
from __future__ import annotations

import argparse
from pathlib import Path

import numpy as np

try:
    from sklearn.linear_model import LogisticRegression
    from skl2onnx import convert_sklearn
    from skl2onnx.common.data_types import FloatTensorType
except ImportError as exc:
    raise SystemExit(
        "Dependencias em falta. Execute: pip install numpy scikit-learn skl2onnx onnx"
    ) from exc


FEATURE_COUNT = 5
VERSIONS = [
    "consumer-v1.0.0",
    "sme-v1.0.0",
    "corporate-v1.0.0",
]


def train_and_export(version: str, output_dir: Path, seed: int) -> Path:
    rng = np.random.default_rng(seed)
    n = 2000
    x = rng.random((n, FEATURE_COUNT))
    # PD sintetica para treino de classificacao default
    weights = np.array([0.9, -0.7, 0.5, 0.4, 0.3])
    logits = x @ weights + rng.normal(0, 0.1, n)
    y = (logits > np.median(logits)).astype(int)

    model = LogisticRegression(max_iter=500)
    model.fit(x, y)

    initial_type = [("feature_vector", FloatTensorType([None, FEATURE_COUNT]))]
    onnx_model = convert_sklearn(model, initial_types=initial_type, target_opset=12)

    output_dir.mkdir(parents=True, exist_ok=True)
    path = output_dir / f"{version}.onnx"
    with open(path, "wb") as f:
        f.write(onnx_model.SerializeToString())
    return path


def main() -> None:
    parser = argparse.ArgumentParser(description="Exportar scorecards para ONNX")
    parser.add_argument("--output", default="artifacts/onnx", help="Diretorio de saida")
    args = parser.parse_args()
    out = Path(args.output)

    for i, version in enumerate(VERSIONS):
        path = train_and_export(version, out, seed=42 + i)
        print(f"OK {path}")


if __name__ == "__main__":
    main()
