# E2E — Homologação CreditAI

> Executar em ambiente de homologação com BD migrada e integrações em modo Stub (ou Production com credenciais do banco).  
> **Objectivo:** preencher a tabela §Registo e anexar evidências em `docs/dossier/`.

## Pré-requisitos

| Item | Verificação |
|------|-------------|
| BD | `ConnectionStrings__CreditAiDatabase` ou `appsettings.json` |
| BD | Migrations aplicadas (`dotnet ef` ou startup automático) |
| Auth | Modo `Development` — login `admin@creditai.local` / password em `Auth:AdminPassword` |
| API dev | `Authorization: Bearer dev` para chamadas directas |
| Testes auto | `dotnet test CreditAI.sln` — **0 falhas** antes de E2E manual |
| Docker | Opcional — testes Postgres/E2E Playwright (Testcontainers) |

### Marcadores de teste (integrações indisponíveis)

Na **finalidade** do pedido:

| Marcador | Efeito |
|----------|--------|
| `CRC-UNAVAILABLE` | CRC falha → entrada manual |
| `PROVIDER-FAIL-Yapily` | Yapily falha → entrada manual |
| `WORLD-CHECK-UNAVAILABLE` | World-Check falha → entrada manual |

---

## Cenários obrigatórios

### 1. Intake com consentimentos RGPD

1. **Pedidos → Novo** — preencher finalidade, montante, segmento Consumer.
2. Marcar consentimentos RGPD obrigatórios.
3. Submeter → pedido criado; audit `CONSENT_RECORDED`.

**Pasta:** `docs/dossier/01-pipeline-core/`  
**Teste auto:** `F1ComplianceTests.Intake_WithConsents_ShouldRecordConsentAudit`

---

### 2. Art. 22 — escalonamento consumo

1. Pedido Consumer com PD elevada ou recomendação que exija revisão.
2. Verificar que `FinalizeDecision` bloqueia auto-aprovação.
3. Enviar para fila de revisão humana.

**Pasta:** `docs/dossier/01-pipeline-core/`  
**Teste auto:** `CreditProcessCompletionTests`, `F1ComplianceTests`

---

### 3. Revisão humana 4-eyes

1. Submeter pedido com «Enviar para revisão humana».
2. **Revisão humana** → aprovar com justificação ≥ caracteres mínimos.
3. Verificar `ReviewDurationMs` e audit `HUMAN_REVIEW_DECISION`.

**Pasta:** `docs/dossier/01-pipeline-core/`  
**Teste auto:** E2E Playwright `SubmitCreditRequest_WithHumanReview_ShouldAllowApproval`

---

### 4. AML — sanções bloqueiam pipeline

1. Pedido com subjectRef que dispare match sanções (stub).
2. Pipeline bloqueado; caso AML criado; audit `AML_SANCTIONS_BLOCKED`.

**Pasta:** `docs/dossier/03-aml-solvency/`  
**Teste auto:** `PipelineAmlSolvencyTests.BuildDecisionSnapshot_WhenSanctionsHit_ShouldBlockAndEscalateAml`

---

### 5. Solvabilidade DSTI/LTI + stress

1. Pedido Consumer com rendimento e encargos.
2. Verificar dossier solvabilidade (`GET /api/solvency/{id}`).
3. Stress +200 bps → escalonamento se aplicável.

**Pasta:** `docs/dossier/03-aml-solvency/`  
**Teste auto:** `PipelineAmlSolvencyTests`, `OpenBankingPipelineTests`

---

### 6. Model Risk — promoção e gate MRM

1. Admin → Modelos — verificar versões aprovadas por segmento.
2. Tentar aprovar modelo sem model card → rejeição.
3. Executar gate: `dotnet run --project tools/CreditAI.MrmGate`.

**Pasta:** `docs/dossier/02-model-risk/`  
**Teste auto:** `F2CompletionTests`, `ModelPromotionGateTests`

---

### 7. Narrativa IA com grounding

1. Pedido com pipeline completo → dossier com narrativa.
2. Verificar `NarrativeGrounded = true` ou narrativa vazia se grounding falhou.
3. Audit `NARRATIVE_GROUNDING_FAILED` quando LLM inventa números.

**Pasta:** `docs/dossier/04-narrative-ai/`  
**Teste auto:** `F4CompletionTests`, `NarrativeGroundingTests`

---

### 8. Entrada manual condicionada (integração indisponível)

1. Criar pedido com finalidade `CRC-UNAVAILABLE`.
2. Pipeline para em `AwaitingManualData` (HTTP 422).
3. **Entrada manual** → preencher formulário → retomar pipeline.

**Pasta:** `docs/dossier/08-manual-data/`  
**Teste auto:** `ManualDataEntryTests`

---

### 9. Early warning + watchlist

1. Pedido decidido → simular sinal EWI (atraso, DSTI, override).
2. Verificar watchlist e escalonamento para revisão.

**Pasta:** `docs/dossier/05-monitoring/`  
**Teste auto:** `EarlyWarningMonitoringTests`, `F5CompletionTests`

---

### 10. Exportações regulatórias

1. `GET /api/regulatory/supervisor-export` — JSON KPIs.
2. `GET /api/regulatory/cirbe-export` — stub CIRBE.
3. `POST /api/regulatory/crc/monthly-report` — submissão CRC.

**Pasta:** `docs/dossier/07-regulatory-exports/`  
**Teste auto:** `SupervisorExportTests`, `OperationalHealthAndCirbeTests`, `CrcMonthlyReportTests`

---

### 11. Auditoria append-only

1. `GET /api/audit-log/export/json` — export completo.
2. (Com Docker) `AuditLogPostgresImmutabilityTests` — triggers bloqueiam UPDATE/DELETE.

**Pasta:** `docs/dossier/06-audit/`  
**Teste auto:** `AuditLogChainTests`, `AuditLogGuardrailTests`

---

### 12. Saúde operacional e integrações

1. `GET /health` → `{ "status": "ok" }`.
2. `GET /api/ops/providers-health` — estado CRC, Yapily, World-Check, etc.
3. ReDoc `/redoc` (Development).

**Pasta:** `docs/dossier/09-e2e/`  
**Teste auto:** `OperationalHealthAndCirbeTests`

---

## Registo de execução

| # | Cenário | Data | Executor | Resultado | Evidência |
|---|---------|------|----------|-----------|-----------|
| 1 | Intake RGPD | | | ☐ OK ☐ Falha | dossier/01-pipeline-core/ |
| 2 | Art. 22 consumo | | | ☐ OK ☐ Falha | dossier/01-pipeline-core/ |
| 3 | Revisão humana | | | ☐ OK ☐ Falha | dossier/01-pipeline-core/ |
| 4 | AML sanções | | | ☐ OK ☐ Falha | dossier/03-aml-solvency/ |
| 5 | Solvabilidade | | | ☐ OK ☐ Falha | dossier/03-aml-solvency/ |
| 6 | Model Risk MRM | | | ☐ OK ☐ Falha | dossier/02-model-risk/ |
| 7 | Narrativa grounding | | | ☐ OK ☐ Falha | dossier/04-narrative-ai/ |
| 8 | Entrada manual | | | ☐ OK ☐ Falha | dossier/08-manual-data/ |
| 9 | EWI / watchlist | | | ☐ OK ☐ Falha | dossier/05-monitoring/ |
| 10 | Exports regulatórios | | | ☐ OK ☐ Falha | dossier/07-regulatory-exports/ |
| 11 | Audit append-only | | | ☐ OK ☐ Falha | dossier/06-audit/ |
| 12 | Saúde operacional | | | ☐ OK ☐ Falha | dossier/09-e2e/ |

**Ambiente:** API ___ · Web ___ · BD ___

**Assinatura compliance:** _________________________ **Data:** __________

---

## Geração automática de evidências

```powershell
.\scripts\generate-homologation-evidence.ps1
.\scripts\generate-homologation-evidence.ps1 -StartApp -ApiUrl "http://localhost:5248"
```

Produz: `.trx`, exports JSON, health/OpenAPI, gate MRM, `REGISTO_EXECUCAO_*.md`.
