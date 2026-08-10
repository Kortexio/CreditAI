# F5 — Competitive (100% Checklist)

- [x] Post-approval early warning indicators (EWI) — arrears, DSTI, open banking, override
- [x] `PostConcessionMonitoringService` + API `MonitoringController` (signals, watchlist, batch, evaluate)
- [x] Active watchlist + escalation to human review on HIGH signals
- [x] `EarlyWarningBatchRunner` + hosted service for periodic evaluation
- [x] Supervisor export (`SupervisorExportService`, AML/EWI/drift/watchlist KPIs)
- [x] Iberian CIRBE export stub (`CirbeExportService`, format `CIRBE-STUB-1.0`)
- [x] Risk dashboard (`RiskDashboardService`, `RiskDashboardController`, KPIs on home)
- [x] UI: `Monitoring.razor`, `Regulatory.razor` (supervisor + CIRBE)
- [x] Centralized policy: `CompetitiveMonitoringPolicy`
- [x] Append-only audit: `CIRBE_EXPORT_BUILT`, `SUPERVISOR_EXPORT_BUILT`, `EWI_*`, `WATCHLIST_ADDED`
- [x] Tests: `EarlyWarningMonitoringTests`, `EarlyWarningBatchRunnerTests`, `SupervisorExportTests`, `OperationalHealthAndCirbeTests`, `F5CompletionTests`
- [x] Documented policy: `docs/compliance/post-concession-monitoring-policy.md`

**F5: 100%** in repository (production CIRBE/FIU = regulator portal integration per tenant).
