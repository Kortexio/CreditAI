# AML/CFT and Solvency Policy (F3)

## AML (Law 83/2017)

| Rule | Implementation |
|-------|----------------|
| Sanctions/PEP screening | `IWorldCheckScreeningClient` before data collection |
| Positive sanctions | Pipeline blocked; case in `aml_cases` |
| PEP / HIGH | Enhanced due diligence (EDD); human review queue |
| UIF reporting | `POST /api/aml/cases/{id}/uif-report` + export `goaml-export` |
| Record retention | Database records + append-only `audit_log` |

Code: `AmlSolvencyCompliancePolicy`, `AmlScreeningService`.

## Solvency (Decree-Law 133/2009)

| Rule | Implementation |
|-------|----------------|
| Consumer mandatory | `DeterministicSolvencyAssessor` with DL 133/2009 notes |
| DSTI / LTI | Calculated with CRC obligations + simulated installment |
| Stress test | +200 bps shock; DSTI threshold 50% |
| Stress failure | CONDITIONAL recommendation + human review |

Code: `DeterministicSolvencyAssessor`, `SOLVENCY` step in pipeline.

## CRC

- Query: `ICrcGateway.ConsultAsync` (never cached).
- Monthly reporting: `ICrcGateway.SubmitMonthlyReportAsync` via `CrcMonthlyReportService`.
