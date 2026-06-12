#!/usr/bin/env python3
"""Detect duplicate subscription records by id, subscriptionNumber, vin__c, or full object."""
import json
import sys
from collections import defaultdict
from pathlib import Path


def load_records(path: Path) -> list[dict]:
    with open(path, encoding="utf-8") as f:
        data = json.load(f)
    if not isinstance(data, list):
        print("Expected JSON array", file=sys.stderr)
        sys.exit(1)
    return data


def analyze(records: list[dict]) -> None:
    by_id = defaultdict(list)
    by_sub = defaultdict(list)
    by_vin = defaultdict(list)
    by_full = defaultdict(list)

    for i, rec in enumerate(records):
        if not isinstance(rec, dict):
            continue
        if rec.get("id"):
            by_id[rec["id"]].append(i)
        if rec.get("subscriptionNumber"):
            by_sub[rec["subscriptionNumber"]].append(i)
        if rec.get("vin__c"):
            by_vin[rec["vin__c"]].append(i)
        key = json.dumps(rec, sort_keys=True, default=str)
        by_full[key].append(i)

    def report(name: str, groups: dict, records: list[dict]) -> None:
        dupes = {k: v for k, v in groups.items() if len(v) > 1}
        if not dupes:
            return
        print(f"\n=== {name} duplicados ({len(dupes)} chaves) ===")
        for key, indices in sorted(dupes.items(), key=lambda x: -len(x)):
            print(f"\n  Chave: {key[:80]}{'...' if len(str(key)) > 80 else ''}")
            print(f"  Ocorrências: {len(indices)}")
            for idx in indices[:5]:
                r = records[idx]
                print(
                    f"    [{idx}] id={r.get('id')} sub={r.get('subscriptionNumber')} "
                    f"vin={r.get('vin__c')}"
                )
            if len(indices) > 5:
                print(f"    ... e mais {len(indices) - 5} índices")

    print(f"\nTotal de registos: {len(records)}")
    print(f"IDs únicos: {len(by_id)}")
    print(f"subscriptionNumber únicos: {len(by_sub)}")
    print(f"VINs únicos: {len(by_vin)}")
    print(
        f"Registos com perfil idêntico (exceto id): "
        f"{sum(1 for v in by_full.values() if len(v) > 1)} grupos"
    )


def main() -> None:
    if len(sys.argv) < 2:
        print("Usage: python tmp-analyze-duplicates.py <payload.json>", file=sys.stderr)
        sys.exit(1)
    path = Path(sys.argv[1])
    records = load_records(path)
    analyze(records)
    report("ID Zuora duplicado", by_id, records)
    report("subscriptionNumber duplicado", by_sub, records)
    report("VIN duplicado", by_vin, records)
    report("Objeto JSON idêntico (exceto id)", by_full, records)


if __name__ == "__main__":
    main()
