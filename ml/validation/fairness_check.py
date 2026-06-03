#!/usr/bin/env python3
"""Validacao de fairness (DI ratio) para model cards — gate F2."""
from __future__ import annotations

import argparse
import sys

MAX_DI_RATIO = 1.25


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--model-version", default="consumer-v1.0.0")
    parser.add_argument("--di-ratio", type=float, default=1.12)
    args = parser.parse_args()

    if args.di_ratio > MAX_DI_RATIO:
        print(f"FAIL {args.model_version}: DI ratio {args.di_ratio} > {MAX_DI_RATIO}", file=sys.stderr)
        return 1

    print(f"PASS {args.model_version}: DI ratio {args.di_ratio}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
