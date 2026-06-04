# Catálogo de funcionalidades — CreditAI

| Módulo | Funcionalidade | API / UI | Base legal / norma |
|--------|----------------|----------|-------------------|
| **Intake** | Criação pedido crédito + consentimentos | `POST /api/credit-requests`, `/requests` | RGPD Art. 6/7 |
| **Pipeline** | Colecta → score → narrativa → package | Interno | Art. 22 RGPD |
| **Scoring** | PD por segmento (Consumer/SME/Corporate) | `GET /api/credit-decisions/{id}` | Model risk / BdP |
| **Human review** | Fila, decisão, batch, histórico | `/api/human-review/*`, `/human-review` | Art. 22 |
| **Explainability** | Explicação decisão | `GET /api/explanations/by-request/{id}` | Art. 22 |
| **AML** | Triagem sanções/PEP, casos, goAML | `/api/aml/*`, `/aml` | Lei 83/2017 |
| **Solvabilidade** | DSTI, LTI, stress | `GET /api/solvency/{id}` | DL 133/2009 |
| **Open banking** | Rendimento verificado Yapily | Pipeline Consumer/SME | PSD2 |
| **CRC** | Consulta + reporte mensal | Pipeline + `POST /api/regulatory/crc/monthly-report` | BPnet |
| **Narrativa IA** | Texto grounded (Ollama/fallback) | Dossier UI | EU AI Act / ADR-001 |
| **Entrada manual** | Dados provider quando integração falha | `/api/manual-data/*`, `/manual-data` | Contingência operacional |
| **Model Risk** | Registry, backtest, drift, aprovação | `/api/models/*`, `/models` | SRB/BdP model risk |
| **Monitorização** | EWI, watchlist, batch | `/api/monitoring/*`, `/monitoring` | Política pós-concessão |
| **Regulatório** | Export supervisor, CIRBE | `/api/regulatory/*`, `/regulatory` | Supervisão |
| **Auditoria** | Log append-only, export CSV/JSON | `/api/audit-log/*`, `/audit-log` | RGPD / auditoria interna |
| **Risco** | Dashboard KPIs | `/api/risk-dashboard/kpis`, home | Gestão risco |
| **Ops** | Saúde integrações | `GET /api/ops/providers-health` | Operacional |
| **Dossier** | Pacote decisão consolidado | `GET /api/dossier/{id}` | Art. 22 / dossier crédito |
| **Auth** | Identity (dev) / Entra (prod) | `/Identity/Account/Login` | Segurança |

## Integrações externas

| Provider | Modo | Configuração |
|----------|------|--------------|
| CRC/BPnet | Stub / Production | `Integrations:Crc`, certificado mTLS |
| World-Check | Stub / Production | `Integrations:WorldCheck` |
| Yapily | Stub / Production | `Integrations:Yapily` |
| Orbis / SABI / IES / Creditsafe | Stub / Production | `Integrations:*` |
| Ollama | On/off | `Ollama:Enabled`, `BaseUrl`, `Model` |

Ver [integrations.md](integrations.md).
