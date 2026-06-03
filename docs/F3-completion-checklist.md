# F3 — AML + solvabilidade (checklist 100%)

- [x] Triagem sanções/PEP (`AmlScreeningService` + World-Check stub/HTTP)
- [x] Match de sanções bloqueia pipeline + caso AML + `AML_SANCTIONS_BLOCKED`
- [x] PEP / risco HIGH → EDD (`AML_PEP_ENHANCED_DUE_DILIGENCE`) sem bloquear se sanções limpas
- [x] Risk rating LOW/MEDIUM/HIGH com fatores documentados em `screeningRefs`
- [x] Reporte UIF (`ReportToUifAsync`) + export goAML XML (`UifGoAmlExportService`)
- [x] UI casos AML (`/aml`) — reportar UIF e descarregar goAML
- [x] Solvabilidade: DSTI, LTI, teste de esforço (+200 bps), notas DL 133/2009 (consumidor)
- [x] Falha de stress → escalonamento `SOLVENCY_STRESS_REVIEW`
- [x] Open banking alimenta rendimento na solvabilidade
- [x] CRC consulta no pipeline (sem cache) + reporte mensal (`ICrcMonthlyReportService`, `RegulatoryController`)
- [x] Dossier inclui AML + solvabilidade (`CreditDossierService`)
- [x] Testes: `PipelineAmlSolvencyTests`, `AmlScreeningServiceTests`, `F3CompletionTests`, `CrcMonthlyReportTests`
- [x] Política: `AmlSolvencyCompliancePolicy`

**F3: 100%** no repositório (World-Check/CRC/goAML produção = credenciais e portal UIF do banco).
