# Registo de homologação automatizado — 20260604-004055

## Execução

| Item | Valor |
|------|-------|
| Data | 2026-06-04T00:41:28.1801192+01:00 |
| Repositório | CreditAI |
| API | https://localhost:7107 |
| API disponível | Sim |
| Exit code testes | 0 |
| Exit code MRM gate | 0 |

## Artefactos gerados

| Item | Caminho |
|------|---------|
| Resultados testes (trx) | docs/dossier/09-e2e/test-results-20260604-004055.trx |
| Gate MRM | docs/dossier/02-model-risk/mrm-gate-20260604-004055.log |
| Health | docs/dossier/09-e2e/http-health-20260604-004055.txt |
| OpenAPI | docs/dossier/09-e2e/http-openapi-20260604-004055.json |
| Saúde integrações | docs/dossier/09-e2e/providers-health-20260604-004055.* |
| Export supervisor | docs/dossier/07-regulatory-exports/supervisor-export-20260604-004055.* |
| Export CIRBE | docs/dossier/07-regulatory-exports/cirbe-export-20260604-004055.* |
| Export audit | docs/dossier/06-audit/audit-export-20260604-004055.json |

## Cenários cobertos por testes automatizados

| # | Cenário | Testes / evidência |
|---|---------|-------------------|
| 1 | Intake RGPD | F1ComplianceTests |
| 2 | Art. 22 | CreditProcessCompletionTests, F1ComplianceTests |
| 3 | Human review | E2E Playwright (requer Docker) |
| 4 | AML sanções | PipelineAmlSolvencyTests |
| 5 | Solvabilidade | PipelineAmlSolvencyTests, OpenBankingPipelineTests |
| 6 | Model Risk MRM | F2CompletionTests, mrm-gate-20260604-004055.log |
| 7 | Narrativa grounding | F4CompletionTests, NarrativeGroundingTests |
| 8 | Entrada manual | ManualDataEntryTests |
| 9 | EWI / watchlist | F5CompletionTests, EarlyWarningMonitoringTests |
| 10 | Exports regulatórios | SupervisorExportTests, exports JSON |
| 11 | Audit append-only | AuditLogChainTests, audit-export JSON |
| 12 | Saúde operacional | OperationalHealthAndCirbeTests, health/providers |

## Próximos passos manuais

1. Executar cenários E2E UI — ver docs/E2E_HOMOLOGACAO.md
2. Capturar screenshots → pastas dossier correspondentes
3. Preencher pen test → docs/dossier/10-seguranca/
4. Assinar tabela em docs/E2E_HOMOLOGACAO.md §Registo

---
_Gerado por scripts/generate-homologation-evidence.ps1_
