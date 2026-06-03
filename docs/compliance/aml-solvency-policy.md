# Política AML/CFT e solvabilidade (F3)

## AML (Lei n.º 83/2017)

| Regra | Implementação |
|-------|----------------|
| Triagem sanções/PEP | `IWorldCheckScreeningClient` antes da recolha de dados |
| Sancões positivas | Pipeline bloqueado; caso em `aml_cases` |
| PEP / HIGH | Diligência reforçada (EDD); fila de revisão humana |
| Comunicação UIF | `POST /api/aml/cases/{id}/uif-report` + export `goaml-export` |
| Conservação | Registos em BD + `audit_log` append-only |

Código: `AmlSolvencyCompliancePolicy`, `AmlScreeningService`.

## Solvabilidade (DL 133/2009)

| Regra | Implementação |
|-------|----------------|
| Obrigatória consumidor | `DeterministicSolvencyAssessor` com notas DL 133/2009 |
| DSTI / LTI | Calculados com encargos CRC + prestação simulada |
| Teste de esforço | Choque +200 bps; limiar DSTI 50% |
| Falha stress | Recomendação CONDITIONAL + revisão humana |

Código: `DeterministicSolvencyAssessor`, passo `SOLVENCY` no pipeline.

## CRC

- Consulta: `ICrcGateway.ConsultAsync` (nunca cacheada).
- Reporte mensal: `ICrcGateway.SubmitMonthlyReportAsync` via `CrcMonthlyReportService`.
