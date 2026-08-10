# Institutional Requirements Matrix — CreditAI

Legend: ✅ Implemented · 🟡 Partial / stub · 🔴 Institutional pending · 🌐 External (bank)

## 2.1 Architecture and business

| # | Requirement | Status | Evidence / notes |
|---|-------------|--------|-------------------|
| 2.1.1 | Deterministic decision pipeline | ✅ | `CreditDecisionPipeline`, F1 tests |
| 2.1.2 | Multi-segment (Consumer/SME/Corporate) | ✅ | `F4CompletionTests`, model cards |
| 2.1.3 | Human review Art. 22 | ✅ | `HumanReviewController`, E2E Playwright |
| 2.1.4 | Consolidated decision dossier | ✅ | `GET /api/dossier/{id}` |
| 2.1.5 | Manual entry contingency integrations | ✅ | `ManualDataController`, `ManualDataEntryTests` |

## 2.2 Information security

| # | Requirement | Status | Evidence / notes |
|---|-------------|--------|-------------------|
| 2.2.1 | Entra ID authentication (production) | 🟡 | Local Development mode; Entra configurable |
| 2.2.2 | RBAC (Analyst, Supervisor, Auditor, Admin…) | ✅ | `CreditAiRoles`, API policies |
| 2.2.3 | Secrets in Key Vault | 🟡 | `Integrations:KeyVault:VaultUri`; local empty |
| 2.2.4 | TLS / HTTPS | ✅ | Kestrel HTTPS; Web redirect |
| 2.2.5 | Homologation pen test | 🔴 | `SECURITY_PEN_TEST_CHECKLIST.md` → dossier/10-security/ |

## 2.3 Resilience and continuity

| # | Requirement | Status | Evidence / notes |
|---|-------------|--------|-------------------|
| 2.3.1 | Health check | ✅ | `GET /health`, evidence script |
| 2.3.2 | Integration health | ✅ | `GET /api/ops/providers-health` |
| 2.3.3 | Deterministic fallback (Ollama off) | ✅ | `NarrativeGroundingTests` |
| 2.3.4 | Manual entry post-provider failure | ✅ | `ManualDataEntryPolicy` |
| 2.3.5 | Documented BCP/DR | 🔴 | Outside repo — institutional governance |

## 2.4 Risk management (model + AI)

| # | Requirement | Status | Evidence / notes |
|---|-------------|--------|-------------------|
| 2.4.1 | Model registry + states | ✅ | `ModelRegistryService`, F2 |
| 2.4.2 | MRM gate (AUC, Gini, Brier, PSI) | ✅ | `CreditAI.MrmGate`, CI |
| 2.4.3 | Versioned model cards | ✅ | `ml/model_cards/*.md` |
| 2.4.4 | Scoring / LLM separation (ADR-001) | ✅ | `ArchitectureBoundaryTests` |
| 2.4.5 | Narrative grounding | ✅ | `GuardedNarrativeWriter` |
| 2.4.6 | Drift / challenger / backtest | ✅ | `ModelDriftMonitorTests`, F2 |
| 2.4.7 | Independent signed validation | 🔴 | Institutional process |

## 2.5 AML/CFT and solvency compliance

| # | Requirement | Status | Evidence / notes |
|---|-------------|--------|-------------------|
| 2.5.1 | Sanctions/PEP screening | ✅ | `AmlScreeningService` |
| 2.5.2 | Sanctions pipeline block | ✅ | `PipelineAmlSolvencyTests` |
| 2.5.3 | PEP/high-risk EDD | ✅ | `AML_PEP_ENHANCED_DUE_DILIGENCE` |
| 2.5.4 | goAML / FIU reporting export | 🟡 | Stub + UI `/aml`; FIU portal 🌐 |
| 2.5.5 | DSTI/LTI/stress consumer | ✅ | `SolvencyController`, F3 |
| 2.5.6 | CRC query + monthly reporting | 🟡 | Stub/BPnet; credentials 🌐 |
| 2.5.7 | World-Check production | 🟡 | HTTP configurable; credentials 🌐 |

## 2.6 Traceability, audit, and supervision

| # | Requirement | Status | Evidence / notes |
|---|-------------|--------|-------------------|
| 2.6.1 | Append-only audit log | ✅ | Migration triggers, `AuditLogChainTests` |
| 2.6.2 | CSV/JSON audit export | ✅ | `AuditLogController` |
| 2.6.3 | Supervisor export | ✅ | `SupervisorExportService`, F5 |
| 2.6.4 | CIRBE export | 🟡 | Stub `CIRBE-STUB-1.0`; portal 🌐 |
| 2.6.5 | Post-disbursement EWI | ✅ | `MonitoringController`, F5 |
| 2.6.6 | Art. 22 explainability | ✅ | `ExplanationsController` |

## Priority Institutional Actions

1. Execute pen test → fill `docs/dossier/10-security/`
2. Approve DPIA with DPO — `docs/compliance/dpia-credit-scoring.md`
3. Configure production credentials (BPnet, World-Check, Yapily, FIU)
4. Independent validator signs production model promotion
5. Execute `generate-homologation-evidence.ps1` and sign E2E table
