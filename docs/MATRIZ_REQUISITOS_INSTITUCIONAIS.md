# Matriz de requisitos institucionais — CreditAI

Legenda: ✅ Implementado · 🟡 Parcial / stub · 🔴 Pendente institucional · 🌐 Externo (banco)

## 2.1 Arquitetura e negócio

| # | Requisito | Estado | Evidência / notas |
|---|-----------|--------|-------------------|
| 2.1.1 | Pipeline determinístico de decisão | ✅ | `CreditDecisionPipeline`, testes F1 |
| 2.1.2 | Multi-segmento (Consumer/SME/Corporate) | ✅ | `F4CompletionTests`, model cards |
| 2.1.3 | Human review Art. 22 | ✅ | `HumanReviewController`, E2E Playwright |
| 2.1.4 | Dossier de decisão consolidado | ✅ | `GET /api/dossier/{id}` |
| 2.1.5 | Entrada manual contingência integrações | ✅ | `ManualDataController`, `ManualDataEntryTests` |

## 2.2 Segurança da informação

| # | Requisito | Estado | Evidência / notas |
|---|-----------|--------|-------------------|
| 2.2.1 | Autenticação Entra ID (produção) | 🟡 | Modo Development local; Entra configurável |
| 2.2.2 | RBAC (Analyst, Supervisor, Auditor, Admin…) | ✅ | `CreditAiRoles`, policies API |
| 2.2.3 | Secrets em Key Vault | 🟡 | `Integrations:KeyVault:VaultUri`; local vazio |
| 2.2.4 | TLS / HTTPS | ✅ | Kestrel HTTPS; redirect Web |
| 2.2.5 | Pen test homologação | 🔴 | `SECURITY_PEN_TEST_CHECKLIST.md` → dossier/10-seguranca/ |

## 2.3 Resiliência e continuidade

| # | Requisito | Estado | Evidência / notas |
|---|-----------|--------|-------------------|
| 2.3.1 | Health check | ✅ | `GET /health`, script evidências |
| 2.3.2 | Saúde integrações | ✅ | `GET /api/ops/providers-health` |
| 2.3.3 | Fallback determinístico (Ollama off) | ✅ | `NarrativeGroundingTests` |
| 2.3.4 | Entrada manual pós-falha provider | ✅ | `ManualDataEntryPolicy` |
| 2.3.5 | BCP/DR documentado | 🔴 | Fora do repo — governação institucional |

## 2.4 Gestão de riscos (modelo + IA)

| # | Requisito | Estado | Evidência / notas |
|---|-----------|--------|-------------------|
| 2.4.1 | Model registry + estados | ✅ | `ModelRegistryService`, F2 |
| 2.4.2 | Gate MRM (AUC, Gini, Brier, PSI) | ✅ | `CreditAI.MrmGate`, CI |
| 2.4.3 | Model cards versionados | ✅ | `ml/model_cards/*.md` |
| 2.4.4 | Separação scoring / LLM (ADR-001) | ✅ | `ArchitectureBoundaryTests` |
| 2.4.5 | Grounding narrativa | ✅ | `GuardedNarrativeWriter` |
| 2.4.6 | Drift / challenger / backtest | ✅ | `ModelDriftMonitorTests`, F2 |
| 2.4.7 | Validação independente assinada | 🔴 | Processo institucional |

## 2.5 Conformidade AML/CFT e solvabilidade

| # | Requisito | Estado | Evidência / notas |
|---|-----------|--------|-------------------|
| 2.5.1 | Triagem sanções/PEP | ✅ | `AmlScreeningService` |
| 2.5.2 | Bloqueio pipeline sanções | ✅ | `PipelineAmlSolvencyTests` |
| 2.5.3 | EDD PEP/risco alto | ✅ | `AML_PEP_ENHANCED_DUE_DILIGENCE` |
| 2.5.4 | Export goAML / reporte UIF | 🟡 | Stub + UI `/aml`; portal UIF 🌐 |
| 2.5.5 | DSTI/LTI/stress consumidor | ✅ | `SolvencyController`, F3 |
| 2.5.6 | CRC consulta + reporte mensal | 🟡 | Stub/BPnet; credenciais 🌐 |
| 2.5.7 | World-Check produção | 🟡 | HTTP configurável; credenciais 🌐 |

## 2.6 Rastreabilidade, auditoria e supervisão

| # | Requisito | Estado | Evidência / notas |
|---|-----------|--------|-------------------|
| 2.6.1 | Audit log append-only | ✅ | Migration triggers, `AuditLogChainTests` |
| 2.6.2 | Export audit CSV/JSON | ✅ | `AuditLogController` |
| 2.6.3 | Export supervisor | ✅ | `SupervisorExportService`, F5 |
| 2.6.4 | Export CIRBE | 🟡 | Stub `CIRBE-STUB-1.0`; portal 🌐 |
| 2.6.5 | EWI pós-concessão | ✅ | `MonitoringController`, F5 |
| 2.6.6 | Explainability Art. 22 | ✅ | `ExplanationsController` |

## Acções institucionais prioritárias

1. Executar pen test → preencher `docs/dossier/10-seguranca/`
2. Aprovar DPIA com DPO — `docs/compliance/dpia-credit-scoring.md`
3. Configurar credenciais produção (BPnet, World-Check, Yapily, UIF)
4. Validador independente assinar promoção modelos em produção
5. Executar `generate-homologation-evidence.ps1` e assinar tabela E2E
