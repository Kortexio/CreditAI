# E2E — CreditAI Homologation

> Execute in homologation environment with migrated DB and integrations in Stub mode (or Production with bank credentials).  
> **Objective:** fill the §Execution Log table and attach evidence in `docs/dossier/`.

## Prerequisites

| Item | Verification |
|------|-------------|
| DB | `ConnectionStrings__CreditAiDatabase` or `appsettings.json` |
| DB | Migrations applied (`dotnet ef` or automatic startup) |
| Auth | `Development` mode — login `admin@creditai.local` / password in `Auth:AdminPassword` |
| API dev | `Authorization: Bearer dev` for direct calls |
| Auto tests | `dotnet test CreditAI.sln` — **0 failures** before manual E2E |
| Docker | Optional — Postgres/E2E Playwright tests (Testcontainers) |

### Test Markers (unavailable integrations)

In request **purpose**:

| Marker | Effect |
|----------|--------|
| `CRC-UNAVAILABLE` | CRC fails → manual entry |
| `PROVIDER-FAIL-Yapily` | Yapily fails → manual entry |
| `WORLD-CHECK-UNAVAILABLE` | World-Check fails → manual entry |

---

## Mandatory Scenarios

### 1. Intake with GDPR consents

1. **Requests → New** — fill purpose, amount, Consumer segment.
2. Check mandatory GDPR consents.
3. Submit → request created; audit `CONSENT_RECORDED`.

**Folder:** `docs/dossier/01-pipeline-core/`  
**Auto test:** `F1ComplianceTests.Intake_WithConsents_ShouldRecordConsentAudit`

---

### 2. Art. 22 — consumer escalation

1. Consumer request with high PD or recommendation requiring review.
2. Verify `FinalizeDecision` blocks auto-approval.
3. Send to human review queue.

**Folder:** `docs/dossier/01-pipeline-core/`  
**Auto test:** `CreditProcessCompletionTests`, `F1ComplianceTests`

---

### 3. 4-eyes human review

1. Submit request with «Send to human review».
2. **Human review** → approve with justification ≥ minimum characters.
3. Verify `ReviewDurationMs` and audit `HUMAN_REVIEW_DECISION`.

**Folder:** `docs/dossier/01-pipeline-core/`  
**Auto test:** E2E Playwright `SubmitCreditRequest_WithHumanReview_ShouldAllowApproval`

---

### 4. AML — sanctions block pipeline

1. Request with subjectRef triggering sanctions match (stub).
2. Pipeline blocked; AML case created; audit `AML_SANCTIONS_BLOCKED`.

**Folder:** `docs/dossier/03-aml-solvency/`  
**Auto test:** `PipelineAmlSolvencyTests.BuildDecisionSnapshot_WhenSanctionsHit_ShouldBlockAndEscalateAml`

---

### 5. DSTI/LTI + stress solvency

1. Consumer request with income and debt burden.
2. Verify solvency dossier (`GET /api/solvency/{id}`).
3. Stress +200 bps → escalation if applicable.

**Folder:** `docs/dossier/03-aml-solvency/`  
**Auto test:** `PipelineAmlSolvencyTests`, `OpenBankingPipelineTests`

---

### 6. Model Risk — promotion and MRM gate

1. Admin → Models — verify approved versions by segment.
2. Try approving model without model card → rejection.
3. Execute gate: `dotnet run --project tools/CreditAI.MrmGate`.

**Folder:** `docs/dossier/02-model-risk/`  
**Auto test:** `F2CompletionTests`, `ModelPromotionGateTests`

---

### 7. AI narrative with grounding

1. Request with complete pipeline → dossier with narrative.
2. Verify `NarrativeGrounded = true` or empty narrative if grounding failed.
3. Audit `NARRATIVE_GROUNDING_FAILED` when LLM invents numbers.

**Folder:** `docs/dossier/04-narrative-ai/`  
**Auto test:** `F4CompletionTests`, `NarrativeGroundingTests`

---

### 8. Conditional manual entry (integration unavailable)

1. Create request with purpose `CRC-UNAVAILABLE`.
2. Pipeline stops at `AwaitingManualData` (HTTP 422).
3. **Manual entry** → fill form → resume pipeline.

**Folder:** `docs/dossier/08-manual-data/`  
**Auto test:** `ManualDataEntryTests`

---

### 9. Early warning + watchlist

1. Decided request → simulate EWI signal (arrears, DSTI, override).
2. Verify watchlist and escalation to review.

**Folder:** `docs/dossier/05-monitoring/`  
**Auto test:** `EarlyWarningMonitoringTests`, `F5CompletionTests`

---

### 10. Regulatory exports

1. `GET /api/regulatory/supervisor-export` — JSON KPIs.
2. `GET /api/regulatory/cirbe-export` — CIRBE stub.
3. `POST /api/regulatory/crc/monthly-report` — CRC submission.

**Folder:** `docs/dossier/07-regulatory-exports/`  
**Auto test:** `SupervisorExportTests`, `OperationalHealthAndCirbeTests`, `CrcMonthlyReportTests`

---

### 11. Append-only audit

1. `GET /api/audit-log/export/json` — complete export.
2. (With Docker) `AuditLogPostgresImmutabilityTests` — triggers block UPDATE/DELETE.

**Folder:** `docs/dossier/06-audit/`  
**Auto test:** `AuditLogChainTests`, `AuditLogGuardrailTests`

---

### 12. Operational health and integrations

1. `GET /health` → `{ "status": "ok" }`.
2. `GET /api/ops/providers-health` — CRC, Yapily, World-Check status, etc.
3. ReDoc `/redoc` (Development).

**Folder:** `docs/dossier/09-e2e/`  
**Auto test:** `OperationalHealthAndCirbeTests`

---

## Execution Log

| # | Scenario | Date | Executor | Result | Evidence |
|---|---------|------|----------|-----------|-----------|
| 1 | GDPR intake | | | ☐ OK ☐ Fail | dossier/01-pipeline-core/ |
| 2 | Art. 22 consumer | | | ☐ OK ☐ Fail | dossier/01-pipeline-core/ |
| 3 | Human review | | | ☐ OK ☐ Fail | dossier/01-pipeline-core/ |
| 4 | AML sanctions | | | ☐ OK ☐ Fail | dossier/03-aml-solvency/ |
| 5 | Solvency | | | ☐ OK ☐ Fail | dossier/03-aml-solvency/ |
| 6 | Model Risk MRM | | | ☐ OK ☐ Fail | dossier/02-model-risk/ |
| 7 | Narrative grounding | | | ☐ OK ☐ Fail | dossier/04-narrative-ai/ |
| 8 | Manual entry | | | ☐ OK ☐ Fail | dossier/08-manual-data/ |
| 9 | EWI / watchlist | | | ☐ OK ☐ Fail | dossier/05-monitoring/ |
| 10 | Regulatory exports | | | ☐ OK ☐ Fail | dossier/07-regulatory-exports/ |
| 11 | Append-only audit | | | ☐ OK ☐ Fail | dossier/06-audit/ |
| 12 | Operational health | | | ☐ OK ☐ Fail | dossier/09-e2e/ |

**Environment:** API ___ · Web ___ · DB ___

**Compliance signature:** _________________________ **Date:** __________

---

## Automatic Evidence Generation

```powershell
.\scripts\generate-homologation-evidence.ps1
.\scripts\generate-homologation-evidence.ps1 -StartApp -ApiUrl "http://localhost:5248"
```

Produces: `.trx`, JSON exports, health/OpenAPI, MRM gate, `EXECUTION_RECORD_*.md`.
