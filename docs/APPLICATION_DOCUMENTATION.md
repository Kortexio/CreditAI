# Application Documentation — CreditAI

## Overview

Multi-segment credit decision platform with deterministic pipeline, model risk management (MRM), AML/solvency compliance, AI narrative with grounding, and post-disbursement monitoring.

## Stack

  Layer   Technology  
 -------- ------------ 
  API   ASP.NET Core 9, controllers, OpenAPI + ReDoc  
  Web   Blazor Server, Identity (dev) / Entra (prod)  
  DB   PostgreSQL 16, EF Core migrations  
  Scoring   Deterministic profile / optional ONNX  
  Narrative   OpenAI-compatible LLM (`Llm:*` / ContextMemory) + deterministic fallback  
  Tests   xUnit, Testcontainers, Playwright E2E  

## Architecture (layers)

```
CreditAI.Web          → Blazor UI
CreditAI.API          → REST API
CreditAI.Application  → use cases, policies
CreditAI.Domain       → entities, enums
CreditAI.Infrastructure → pipeline, integrations, persistence
```

Inviolable boundary: **LLM/narrative never alters scoring** (ADR-001).

## Main Flow

```mermaid
flowchart LR
  A[Intake + consents] --> B[COLLECT providers]
  B --> C{Integration OK?}
  C --> No  D[Manual entry]
  D --> B
  C --> Yes  E[SCORE deterministic]
  E --> F[NARRATIVE grounded]
  F --> G[PACKAGE dossier]
  G --> H{Human review?}
  H --> Yes  I[Human review queue]
  H --> No  J[Finalize]
  I --> J
  J --> K[EWI monitoring]
```

## Main Endpoints

See complete catalog in [FEATURE_CATALOG.md](FEATURE_CATALOG.md).

- `GET /health` — health check
- `POST /api/credit-requests` — intake
- `GET /api/credit-decisions/{id}` — decision
- `GET /api/dossier/{id}` — consolidated dossier
- `GET /api/human-review/queue` — review queue
- `GET /api/audit-log/export/json` — audit export
- `GET /api/regulatory/supervisor-export` — supervision KPIs

Interactive documentation (Development): `/redoc`

## Security

- **Development:** Identity + Bearer `dev` in API
- **Production:** Entra ID JWT + OIDC Web
- Roles: Analyst, Supervisor, Auditor, RiskValidator, AmlOfficer, Admin
- Secrets: Azure Key Vault (`Integrations:KeyVault:VaultUri`)
- Append-only audit log (PostgreSQL triggers)

## F1–F5 Compliance

  Phase   Scope  
 ------ -------- 
  F1   Pipeline, scoring, human review, GDPR, CRC  
  F2   Model registry, MRM gate, ONNX, drift  
  F3   AML, solvency, FIU, CRC reporting  
  F4   Multi-segment, grounding, open banking  
  F5   EWI, watchlist, supervisor/CIRBE exports  

Checklists: `docs/F1-completion-checklist.md` … `F5-completion-checklist.md`

## Model Cards

Location: `ml/model_cards/{segment}-v1.0.0.md`  
Validation: `dotnet run --project tools/CreditAI.MrmGate`

## References

- Architecture: `docs/ARCHITECTURE.md`, `docs/architecture-pipeline.md`
- LLM/scoring ADR: `docs/architecture/ADR-001-llm-scoring-separation.md`
- Policies: `docs/compliance/`
