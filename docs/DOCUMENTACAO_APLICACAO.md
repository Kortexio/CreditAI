# Documentação da aplicação — CreditAI

## Visão geral

Plataforma de decisão de crédito multi-segmento com pipeline determinístico, gestão de risco de modelos (MRM), conformidade AML/solvabilidade, narrativa IA com grounding e monitorização pós-concessão.

## Stack

| Camada | Tecnologia |
|--------|------------|
| API | ASP.NET Core 9, controllers, OpenAPI + ReDoc |
| Web | Blazor Server, Identity (dev) / Entra (prod) |
| BD | PostgreSQL 16, EF Core migrations |
| Scoring | Deterministic profile / ONNX opcional |
| Narrativa | Ollama on-prem + fallback determinístico |
| Testes | xUnit, Testcontainers, Playwright E2E |

## Arquitectura (camadas)

```
CreditAI.Web          → UI Blazor
CreditAI.API          → REST API
CreditAI.Application  → casos de uso, policies
CreditAI.Domain       → entidades, enums
CreditAI.Infrastructure → pipeline, integrações, persistência
```

Fronteira inviolável: **LLM/narrativa nunca altera scoring** (ADR-001).

## Fluxo principal

```mermaid
flowchart LR
  A[Intake + consentimentos] --> B[COLLECT providers]
  B --> C{Integração OK?}
  C -->|Não| D[Entrada manual]
  D --> B
  C -->|Sim| E[SCORE determinístico]
  E --> F[NARRATIVE grounded]
  F --> G[PACKAGE dossier]
  G --> H{Revisão humana?}
  H -->|Sim| I[Fila human review]
  H -->|Não| J[Finalize]
  I --> J
  J --> K[Monitorização EWI]
```

## Endpoints principais

Ver catálogo completo em [CATALOGO_FUNCIONALIDADES.md](CATALOGO_FUNCIONALIDADES.md).

- `GET /health` — health check
- `POST /api/credit-requests` — intake
- `GET /api/credit-decisions/{id}` — decisão
- `GET /api/dossier/{id}` — dossier consolidado
- `GET /api/human-review/queue` — fila revisão
- `GET /api/audit-log/export/json` — export auditoria
- `GET /api/regulatory/supervisor-export` — KPIs supervisão

Documentação interactiva (Development): `/redoc`

## Segurança

- **Development:** Identity + Bearer `dev` na API
- **Produção:** Entra ID JWT + OIDC Web
- Roles: Analyst, Supervisor, Auditor, RiskValidator, AmlOfficer, Admin
- Secrets: Azure Key Vault (`Integrations:KeyVault:VaultUri`)
- Audit log append-only (triggers PostgreSQL)

## Conformidade F1–F5

| Fase | Âmbito |
|------|--------|
| F1 | Pipeline, scoring, human review, RGPD, CRC |
| F2 | Model registry, MRM gate, ONNX, drift |
| F3 | AML, solvabilidade, UIF, CRC reporte |
| F4 | Multi-segmento, grounding, open banking |
| F5 | EWI, watchlist, exports supervisor/CIRBE |

Checklists: `docs/F1-completion-checklist.md` … `F5-completion-checklist.md`

## Model cards

Localização: `ml/model_cards/{segment}-v1.0.0.md`  
Validação: `dotnet run --project tools/CreditAI.MrmGate`

## Referências

- Blueprint: `blueprint_credit_ai.md`
- ADR LLM/scoring: `docs/architecture/ADR-001-llm-scoring-separation.md`
- Políticas: `docs/compliance/`
