# Evidence Dossier — CreditAI Homologation

> Attach screenshots, JSON exports, `.trx` files, and execution records by folder.  
> Automatically generate base: `.\scripts\generate-homologation-evidence.ps1`

## Structure

| Folder | E2E scenarios | Minimum evidence |
|--------|---------------|------------------|
| [01-pipeline-core/](01-pipeline-core/) | #1–3 | GDPR (RGPD) intake, Art. 22, human review |
| [02-model-risk/](02-model-risk/) | #6 | MRM gate, model cards, backtest |
| [03-aml-solvency/](03-aml-solvency/) | #4–5 | AML sanctions, solvency, goAML |
| [04-narrative-ai/](04-narrative-ai/) | #7 | Grounded narrative, audit grounding failure |
| [05-monitoring/](05-monitoring/) | #9 | EWI, watchlist |
| [06-audit/](06-audit/) | #11 | JSON audit export, hash chain |
| [07-regulatory-exports/](07-regulatory-exports/) | #10 | Supervisor, CIRBE, monthly CRC |
| [08-manual-data/](08-manual-data/) | #8 | Manual form, resume pipeline |
| [09-e2e/](09-e2e/) | #12 + auto | `.trx`, health, OpenAPI, `EXECUTION_RECORD_*.md` |
| [10-security/](10-security/) | — | Pen test checklist + PDF report |

## Naming conventions

### Screenshots
```
{nn}-{area}-{description-kebab}-{yyyyMMdd-HHmmss}.png
```
Example: `01-pipeline-human-review-20260603-120000.png`

### Markdown records
```
EXECUTION_RECORD_{yyyyMMdd-HHmmss}.md
UI_RECORD_{yyyyMMdd-HHmmss}.md
E2E_MANUAL_RECORD_{yyyyMMdd}.md
```

### Technical artifacts
| Pattern | Type |
|---------|------|
| `test-results-{timestamp}.trx` | xUnit results |
| `mrm-gate-{timestamp}.log` | MRM gate |
| `audit-export-{timestamp}.json` | Audit export |
| `supervisor-export-{timestamp}.json` | Supervisor KPIs |
| `cirbe-export-{timestamp}.json` | CIRBE export |
| `http-health-{timestamp}.txt` | Health check |
| `http-openapi-{timestamp}.json` | OpenAPI spec |
| `providers-health-{timestamp}.json` | Integration health |

## Generated records

After running the script, see `09-e2e/EXECUTION_RECORD_*.md` for complete index.

## Signatures

| Role | Name | Date | Signature |
|------|------|------|-----------|
| Technical lead | | | |
| Compliance | | | |
| Model validator | | | |
