# Feature Catalog — CreditAI

| Module | Feature | API / UI | Legal basis / standard |
|--------|---------|----------|------------------------|
| **Intake** | Credit request creation + consents | `POST /api/credit-requests`, `/requests` | GDPR Art. 6/7 |
| **Pipeline** | Collect → score → narrative → package | Internal | Art. 22 GDPR |
| **Scoring** | PD by segment (Consumer/SME/Corporate) | `GET /api/credit-decisions/{id}` | Model risk / Banco de Portugal |
| **Human review** | Queue, decision, batch, history | `/api/human-review/*`, `/human-review` | Art. 22 |
| **Explainability** | Decision explanation | `GET /api/explanations/by-request/{id}` | Art. 22 |
| **AML** | Sanctions/PEP screening, cases, goAML | `/api/aml/*`, `/aml` | Law 83/2017 |
| **Solvency** | DSTI, LTI, stress | `GET /api/solvency/{id}` | DL 133/2009 |
| **Open banking** | Verified income Yapily | Consumer/SME pipeline | PSD2 |
| **CRC** | Query + monthly reporting | Pipeline + `POST /api/regulatory/crc/monthly-report` | BPnet |
| **AI Narrative** | Grounded text (OpenAI-compatible LLM / fallback) | Dossier UI | EU AI Act / ADR-001 |
| **Manual entry** | Provider data when integration fails | `/api/manual-data/*`, `/manual-data` | Operational contingency |
| **Model Risk** | Registry, backtest, drift, approval | `/api/models/*`, `/models` | SRB/Banco de Portugal model risk |
| **Monitoring** | EWI, watchlist, batch | `/api/monitoring/*`, `/monitoring` | Post-disbursement policy |
| **Regulatory** | Supervisor export, CIRBE | `/api/regulatory/*`, `/regulatory` | Supervision |
| **Audit** | Append-only log, CSV/JSON export | `/api/audit-log/*`, `/audit-log` | GDPR / internal audit |
| **Risk** | KPI dashboard | `/api/risk-dashboard/kpis`, home | Risk management |
| **Ops** | Integration health | `GET /api/ops/providers-health` | Operational |
| **Dossier** | Consolidated decision package | `GET /api/dossier/{id}` | Art. 22 / credit dossier |
| **Auth** | Identity (dev) / Entra (prod) | `/Identity/Account/Login` | Security |

## External Integrations

| Provider | Mode | Configuration |
|----------|------|---------------|
| CRC/BPnet | Stub / Production | `Integrations:Crc`, mTLS certificate |
| World-Check | Stub / Production | `Integrations:WorldCheck` |
| Yapily | Stub / Production | `Integrations:Yapily` |
| Orbis / SABI / IES / Creditsafe | Stub / Production | `Integrations:*` |
| LLM (OpenAI-compatible) | On/off | `Llm:Enabled`, `BaseUrl`, `Model` (optional ContextMemory) |

See [integrations.md](integrations.md).
