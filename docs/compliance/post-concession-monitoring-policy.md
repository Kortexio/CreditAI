# Post-Origination Monitoring Policy (F5)

## Early warning indicators (EBA GL section 8)

| Signal | Typical severity | Source |
|--------|-----------------|--------|
| `PAYMENT_DELAY` | HIGH | Test marker / collections integration |
| `OPEN_BANKING_STRESS` | HIGH/MEDIUM | Yapily stub or `income_stability_index` < 0.5 |
| `DSTI_DETERIORATION` | MEDIUM/HIGH | DSTI ≥ 48% or test marker |
| `OVERRIDE_FOLLOWUP` | LOW | APPROVED decision with human override |

Simulation markers in `Purpose`: `EWI-DPD-30`, `EWI-OPENBANK-STRESS`, `EWI-DSTI-RISE`.

## Watchlist and escalation

1. Watchlist entry (`ACTIVE`) when ≥1 **HIGH** signal or ≥2 **MEDIUM** signals (`CompetitiveMonitoringPolicy.RequiresWatchlistEntry`).
2. Escalation to human review queue when **HIGH** signal present (`RequiresHumanReviewEscalation`).
3. Audit: `EWI_SIGNALS_DETECTED`, `WATCHLIST_ADDED`, `EWI_ESCALATED_HUMAN_REVIEW`.

## Regulatory / supervisor exports

| Export | Format | Audit |
|--------|--------|-------|
| CIRBE (Iberian stub) | `CIRBE-STUB-1.0`, institution `PT-CREDITAI` | `CIRBE_EXPORT_BUILT` |
| Supervisor package | Decisions + EWI/watchlist/drift/AML counts | `SUPERVISOR_EXPORT_BUILT` |

Production: replace stubs with Banco de Portugal / supervisor connectors per tenant, maintaining the same boundary (data already calculated, no LLM).

## Risk dashboard

KPIs exposed at `/api/risk-dashboard/kpis`: active requests, human review queue, daily approvals, AML escalations, approval rate, active watchlist, drift and EWI (last 7 days).
