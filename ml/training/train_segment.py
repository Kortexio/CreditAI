#!/usr/bin/env python3
"""Treino sintetico de scorecard por segmento (artefacto para MLOps / documentacao F2)."""
from __future__ import annotations

import argparse
from pathlib import Path

import numpy as np

try:
    from sklearn.linear_model import LogisticRegression
except ImportError as exc:
    raise SystemExit("pip install numpy scikit-learn") from exc


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--segment", choices=["consumer", "sme", "corporate"], default="consumer")
    parser.add_argument("--version", required=True)
    parser.add_argument("--output", type=Path, default=Path("ml/artifacts"))
    args = parser.parse_args()

    rng = np.random.default_rng(hash(args.version) % 2**32)
    x = rng.random((1500, 5))
    y = (x.sum(axis=1) > 2.5).astype(int)
    model = LogisticRegression(max_iter=300)
    model.fit(x, y)

    args.output.mkdir(parents=True, exist_ok=True)
    out = args.output / f"{args.version}.pkl"
    import pickle

    with open(out, "wb") as f:
        pickle.dump(model, f)
    print(f"OK treino {args.segment} -> {out}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
