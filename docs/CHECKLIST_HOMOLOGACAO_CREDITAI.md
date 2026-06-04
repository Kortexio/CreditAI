# Checklist de Homologação — CreditAI

> Plataforma de decisão de crédito conforme blueprint F1–F5.  
> **Nota regulatória:** o BdP não homologa software; a instituição deve demonstrar conformidade em SREP/inspeções com este pacote de evidências.

## F1 — Núcleo conforme (RGPD, Art. 22, human review, CRC)

- [x] Pipeline determinístico com auditoria `PIPELINE_*`
- [x] Motor de scoring por segmento + registry aprovado
- [x] Human review + override + `ReviewDurationMs` mínimo
- [x] Auditoria append-only + cadeia de hash
- [x] Consentimentos RGPD no intake + `CONSENT_RECORDED`
- [x] Art. 22 — escalonamento consumo + gate `FinalizeDecision`
- [x] CRC consulta no pipeline (stub dev; BPnet Production configurável)
- [x] Testes: `F1ComplianceTests`, `CreditProcessCompletionTests`

## F2 — Model Risk Management

- [x] `ModelRegistryService` — Draft / Approved / Retired
- [x] `ModelPromotionGate` — AUC, Gini, Brier, PSI, fairness, backtest
- [x] Model cards versionados em `ml/model_cards/` + gate `CreditAI.MrmGate`
- [x] Backtesting + challenger + drift (`ModelDriftMonitor`)
- [x] ONNX scoring + separação LLM/scoring (ADR-001)
- [x] CI gate MRM no `azure-pipelines.yml`
- [x] Testes: `F2CompletionTests`, `ModelPromotionGateTests`, `OnnxScoringTests`

## F3 — AML + solvabilidade

- [x] Triagem sanções/PEP (World-Check stub/HTTP)
- [x] Match sanções bloqueia pipeline + `AML_SANCTIONS_BLOCKED`
- [x] PEP / risco HIGH → EDD sem bloquear se sanções limpas
- [x] Reporte UIF + export goAML XML
- [x] Solvabilidade: DSTI, LTI, teste esforço (+200 bps)
- [x] Open banking alimenta rendimento verificado
- [x] CRC reporte mensal (`POST /api/regulatory/crc/monthly-report`)
- [x] Testes: `PipelineAmlSolvencyTests`, `F3CompletionTests`, `CrcMonthlyReportTests`

## F4 — Multi-segmento + IA narrativa

- [x] Scoring Consumer / SME / Corporate com modelos aprovados
- [x] `INarrativeWriter` separado de `IScoringEngine` (testes arquitetura)
- [x] Grounding numérico — narrativa só persistida se `NarrativeGrounded = true`
- [x] Ollama on-prem com fallback determinístico
- [x] Open banking Yapily (Consumer/SME)
- [x] Entrada manual condicionada quando integração falha (`ManualDataEntryPolicy`)
- [x] Testes: `F4CompletionTests`, `NarrativeGroundingTests`, `ManualDataEntryTests`

## F5 — Monitorização pós-concessão

- [x] Early warning indicators (EWI) + batch runner
- [x] Watchlist + escalonamento human review
- [x] Export supervisor (`GET /api/regulatory/supervisor-export`)
- [x] Export CIRBE stub (`GET /api/regulatory/cirbe-export`)
- [x] Dashboard risco (`GET /api/risk-dashboard/kpis`)
- [x] Testes: `F5CompletionTests`, `SupervisorExportTests`, `EarlyWarningMonitoringTests`

## RGPD / EU AI Act (documentação)

- [x] DPIA rascunho — [compliance/dpia-credit-scoring.md](compliance/dpia-credit-scoring.md)
- [x] ROPA — [compliance/ropa.md](compliance/ropa.md)
- [x] Explainability Art. 22 — `GET /api/explanations/by-request/{id}`
- [ ] DPIA aprovada e assinada pelo DPO
- [ ] Registo UE AI Act (quando aplicável)

## Execução homologação (evidências)

- [x] Testes automatizados — `dotnet test CreditAI.sln` (115 aprovados, 3 ignorados sem Docker — 2026-06-04)
- [x] Gate MRM — `docs/dossier/02-model-risk/mrm-gate-*.log`
- [ ] Cenários E2E 1–12 manuais/UI — ver [E2E_HOMOLOGACAO.md](E2E_HOMOLOGACAO.md) §Registo
- [x] Dossier base em `docs/dossier/` via `scripts/generate-homologation-evidence.ps1`
- [ ] Pen test — [SECURITY_PEN_TEST_CHECKLIST.md](SECURITY_PEN_TEST_CHECKLIST.md) → `dossier/10-seguranca/`

## Operacional

- [x] Health check `GET /health`
- [x] ReDoc (Development) — `/redoc`
- [x] OpenAPI — `/openapi/v1.json`
- [x] Secrets fora do repositório (`.env.example`, Key Vault produção)
- [x] CI pipeline — `azure-pipelines.yml`
- [ ] Deploy Azure / on-prem documentado e executado em ambiente de homologação
- [ ] Credenciais produção: BPnet CRC, World-Check, Yapily, UIF, CIRBE

---

_Data homologação:_ __________ _Responsável compliance:_ __________ _Responsável técnico:_ __________
