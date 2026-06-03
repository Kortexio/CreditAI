# F5 — Competitivo (checklist 100%)

- [x] Early warning indicators (EWI) pós-concessão — atrasos, DSTI, open banking, override
- [x] `PostConcessionMonitoringService` + API `MonitoringController` (sinais, watchlist, batch, evaluate)
- [x] Watchlist ativa + escalonamento para human review em sinais HIGH
- [x] `EarlyWarningBatchRunner` + hosted service para avaliação periódica
- [x] Exportação supervisor (`SupervisorExportService`, KPIs AML/EWI/drift/watchlist)
- [x] Exportação CIRBE ibérica stub (`CirbeExportService`, formato `CIRBE-STUB-1.0`)
- [x] Dashboard de risco (`RiskDashboardService`, `RiskDashboardController`, KPIs na home)
- [x] UI: `Monitoring.razor`, `Regulatory.razor` (supervisor + CIRBE)
- [x] Política centralizada: `CompetitiveMonitoringPolicy`
- [x] Auditoria append-only: `CIRBE_EXPORT_BUILT`, `SUPERVISOR_EXPORT_BUILT`, `EWI_*`, `WATCHLIST_ADDED`
- [x] Testes: `EarlyWarningMonitoringTests`, `EarlyWarningBatchRunnerTests`, `SupervisorExportTests`, `OperationalHealthAndCirbeTests`, `F5CompletionTests`
- [x] Política documentada: `docs/compliance/post-concession-monitoring-policy.md`

**F5: 100%** no repositório (CIRBE/UIF produção = integração portal regulador por tenant).
