# F3 — AML + Solvency (100% Checklist)

- [x] Sanctions/PEP screening (`AmlScreeningService` + World-Check stub/HTTP)
- [x] Sanctions match blocks pipeline + AML case + `AML_SANCTIONS_BLOCKED`
- [x] PEP / HIGH risk → EDD (`AML_PEP_ENHANCED_DUE_DILIGENCE`) without blocking if sanctions clear
- [x] Risk rating LOW/MEDIUM/HIGH with factors documented in `screeningRefs`
- [x] FIU reporting (`ReportToUifAsync`) + goAML XML export (`UifGoAmlExportService`)
- [x] AML cases UI (`/aml`) — report FIU and download goAML
- [x] Solvency: DSTI, LTI, stress test (+200 bps), DL 133/2009 notes (consumer)
- [x] Stress failure → escalation `SOLVENCY_STRESS_REVIEW`
- [x] Open banking feeds income into solvency
- [x] CRC consultation in pipeline (no cache) + monthly report (`ICrcMonthlyReportService`, `RegulatoryController`)
- [x] Dossier includes AML + solvency (`CreditDossierService`)
- [x] Tests: `PipelineAmlSolvencyTests`, `AmlScreeningServiceTests`, `F3CompletionTests`, `CrcMonthlyReportTests`
- [x] Policy: `AmlSolvencyCompliancePolicy`

**F3: 100%** in repository (production World-Check/CRC/goAML = credentials and bank's FIU portal).
