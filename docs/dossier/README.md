# Dossier de evidências — Homologação CreditAI

> Anexar screenshots, exports JSON, `.trx` e registos de execução por pasta.  
> Gerar base automaticamente: `.\scripts\generate-homologation-evidence.ps1`

## Estrutura

| Pasta | Cenários E2E | Evidências mínimas |
|-------|--------------|-------------------|
| [01-pipeline-core/](01-pipeline-core/) | #1–3 | Intake RGPD, Art. 22, human review |
| [02-model-risk/](02-model-risk/) | #6 | Gate MRM, model cards, backtest |
| [03-aml-solvency/](03-aml-solvency/) | #4–5 | AML sanções, solvabilidade, goAML |
| [04-narrative-ai/](04-narrative-ai/) | #7 | Narrativa grounded, audit grounding failed |
| [05-monitoring/](05-monitoring/) | #9 | EWI, watchlist |
| [06-audit/](06-audit/) | #11 | Export JSON audit, cadeia hash |
| [07-regulatory-exports/](07-regulatory-exports/) | #10 | Supervisor, CIRBE, CRC mensal |
| [08-manual-data/](08-manual-data/) | #8 | Formulário manual, retomar pipeline |
| [09-e2e/](09-e2e/) | #12 + auto | `.trx`, health, OpenAPI, `REGISTO_EXECUCAO_*.md` |
| [10-seguranca/](10-seguranca/) | — | Pen test checklist + relatório PDF |

## Convenções de nomenclatura

### Screenshots
```
{nn}-{area}-{descricao-kebab}-{yyyyMMdd-HHmmss}.png
```
Exemplo: `01-pipeline-human-review-20260603-120000.png`

### Registos Markdown
```
REGISTO_EXECUCAO_{yyyyMMdd-HHmmss}.md
REGISTO_E2E_MANUAL_{yyyyMMdd}.md
```

### Artefactos técnicos
| Padrão | Tipo |
|--------|------|
| `test-results-{timestamp}.trx` | Resultados xUnit |
| `mrm-gate-{timestamp}.log` | Gate MRM |
| `audit-export-{timestamp}.json` | Export auditoria |
| `supervisor-export-{timestamp}.json` | KPIs supervisão |
| `cirbe-export-{timestamp}.json` | Export CIRBE |
| `http-health-{timestamp}.txt` | Health check |
| `http-openapi-{timestamp}.json` | OpenAPI spec |
| `providers-health-{timestamp}.json` | Saúde integrações |

## Registos gerados

Após executar o script, consultar `09-e2e/REGISTO_EXECUCAO_*.md` para índice completo.

## Assinaturas

| Papel | Nome | Data | Assinatura |
|-------|------|------|------------|
| Responsável técnico | | | |
| Compliance | | | |
| Model validator | | | |
