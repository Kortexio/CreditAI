# Política de monitorização pós-concessão (F5)

## Early warning indicators (EBA GL secção 8)

| Sinal | Severidade típica | Origem |
|-------|-------------------|--------|
| `PAYMENT_DELAY` | HIGH | Marcador de teste / integração cobrança |
| `OPEN_BANKING_STRESS` | HIGH/MEDIUM | Yapily stub ou `income_stability_index` &lt; 0,5 |
| `DSTI_DETERIORATION` | MEDIUM/HIGH | DSTI ≥ 48% ou marcador de teste |
| `OVERRIDE_FOLLOWUP` | LOW | Decisão APPROVED com override humano |

Marcadores de simulação em `Purpose`: `EWI-DPD-30`, `EWI-OPENBANK-STRESS`, `EWI-DSTI-RISE`.

## Watchlist e escalonamento

1. Entrada na watchlist (`ACTIVE`) quando há ≥1 sinal **HIGH** ou ≥2 sinais **MEDIUM** (`CompetitiveMonitoringPolicy.RequiresWatchlistEntry`).
2. Escalonamento para fila de revisão humana quando há sinal **HIGH** (`RequiresHumanReviewEscalation`).
3. Auditoria: `EWI_SIGNALS_DETECTED`, `WATCHLIST_ADDED`, `EWI_ESCALATED_HUMAN_REVIEW`.

## Exportações regulatórias / supervisor

| Export | Formato | Auditoria |
|--------|---------|-----------|
| CIRBE (ibérico stub) | `CIRBE-STUB-1.0`, instituição `PT-CREDITAI` | `CIRBE_EXPORT_BUILT` |
| Pacote supervisor | Decisões + contagens EWI/watchlist/drift/AML | `SUPERVISOR_EXPORT_BUILT` |

Produção: substituir stubs por conectores Banco de Portugal / supervisor por tenant, mantendo a mesma fronteira (dados já calculados, sem LLM).

## Dashboard de risco

KPIs expostos em `/api/risk-dashboard/kpis`: pedidos ativos, fila human review, aprovações do dia, escalonamentos AML, taxa de aprovação, watchlist ativa, drift e EWI (últimos 7 dias).
