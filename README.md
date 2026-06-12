# CreditAI

Plataforma de decisão de crédito com IA, arquitetura em camadas, auditoria imutável e conformidade regulatória F1-F5.

## ✨ Features Principais

- ✅ **Pipeline Automático** - Decisão em 5-15 segundos com 11 integrações paralelas
- ✅ **6 Agentes IA** - Coleta e normalização especializada (Behavioral, Financial, Income, etc.)
- ✅ **ML Scoring** - Modelos por segmento (Consumer/SME/Corporate) com SHAP explainability
- ✅ **OCR + AI Parsing** - Upload de documentos → extração automática de dados (Tesseract + Ollama)
- ✅ **Entrada Manual Robusta** - Fallback quando APIs falham + UI forms dinâmicos
- ✅ **Conformidade F1-F5** - Gates regulatórios + revisão humana obrigatória
- ✅ **Audit Log Imutável** - Hash chain SHA-256, rastreabilidade completa
- ✅ **Expansão Ibérica** - Suporte Portugal (CRC) e Espanha (CIRBE)
- ✅ **Early Warning System** - Monitoramento pós-concessão automático (60 min)
- ✅ **Model Risk Management** - Registry, backtesting, drift monitoring (PSI)
- ✅ **100% On-Premise** - LLM local (Ollama), OCR local (Tesseract), sem cloud
- ✅ **Multi-tenant** - RLS PostgreSQL + EF Core tenant filter

## 📚 Documentação

- **[Arquitetura Completa](./docs/ARCHITECTURE.md)** - Visão geral do sistema, componentes e tech stack
- **[Pipeline Detalhado](./docs/architecture-pipeline.md)** - Fluxo completo fase por fase
- **[Diagrama Visual (Mermaid)](./docs/pipeline-diagram.mmd)** - Fluxo visual do pipeline
- **[Integrações](./docs/integrations.md)** - Configuração de data providers (CRC, CIRBE, APIs)
- **[Document Processing (OCR + AI)](./docs/document-processing.md)** - Upload e extração automática de dados

## 🚀 Quick Start

### Requisitos

- .NET SDK 9.0
- PostgreSQL 9.0+ (ou Docker Desktop)
- Ollama (opcional, para narrativas IA)
- Tesseract OCR (opcional, para processamento de documentos)

### Arranque Local

1. **Preparar variáveis de ambiente:**
   ```bash
   cp .env.example .env
   ```

2. **Subir PostgreSQL:**
   ```bash
   docker compose up -d
   docker compose ps  # Validar estado
   ```

3. **Executar aplicações (dois terminais):**
   
   Terminal 1 - API:
   ```bash
   cd src/CreditAI.API
   dotnet run
   # → https://localhost:7257
   # → Docs: https://localhost:7257/redoc
   ```
   
   Terminal 2 - Web:
   ```bash
   cd src/CreditAI.Web
   dotnet run
   # → http://localhost:5188
   ```

4. **Login inicial:**
   - URL: `http://localhost:5188`
   - Email: `admin@creditai.local`
   - Password: `Lara@2308`

As migrações são aplicadas automaticamente no startup.

## 🔧 Configuração

### Connection String (PostgreSQL)

Padrão (development):
```
Host=192.168.68.60;Port=5432;Database=creditai;Username=creditai;Password=lara@2308;
```

Customizar via variável de ambiente:
```bash
export ConnectionStrings__CreditAiDatabase="Host=localhost;..."
```

### Integrações (Stub vs Production)

Por padrão, todas as integrações estão em modo **Stub** (desenvolvimento):
```bash
Integrations__Crc__Mode=Stub
Integrations__Yapily__Mode=Stub
Integrations__Citius__Mode=Manual  # Apenas entrada manual
# ... etc
```

Para ativar integrações reais, ver [docs/integrations.md](./docs/integrations.md).

## 🏗️ Arquitetura de Alto Nível

```
┌─────────────────────────────────────────────────────────────┐
│  CREDIT DECISION PIPELINE (5-15 segundos)                   │
├─────────────────────────────────────────────────────────────┤
│                                                             │
│  1. INTAKE → Validação e criação do pedido                  │
│  2. REGULATORY → CRC (PT) ou CIRBE (ES)                     │
│  3. EXTERNAL DATA → 11 data providers paralelos             │
│  4. AI AGENTS → 6 agentes normalizam (50+ features)         │
│  5. ML SCORING → PD + Rating + SHAP values                  │
│  6. SOLVENCY RULES → Gates F1-F5 (compliance)               │
│  7. NARRATIVE AI → Relatório Ollama (LLM local)             │
│  8. DECISION SNAPSHOT → Consolidação                        │
│  9. AUDIT LOG → Hash chain imutável                         │
│ 10. HUMAN REVIEW → Supervisor aprova/rejeita               │
│ 11. MONITORING → Early Warning System (contínuo)            │
│                                                             │
└─────────────────────────────────────────────────────────────┘
```

**Fallback robusto:** Se qualquer API falhar → entrada manual de dados (UI forms ou upload de documentos com OCR).

**100% on-premise:** Ollama (LLM) e Tesseract (OCR) rodando localmente. Zero data leakage.

Ver detalhes em [docs/ARCHITECTURE.md](./docs/ARCHITECTURE.md).

---

## 📄 Processamento de Documentos (OCR + IA) - NOVO!

Upload de PDFs/imagens → extração automática de dados:

```bash
POST /api/documents/{requestId}/process
  - file: documento.pdf
  - sourceKey: "Citius"  # ou CRC, WorldCheck, etc.
  - segment: "Sme"
```

**Fluxo:**
1. **OCR** (Tesseract) → extrai texto
2. **AI Parsing** (Ollama local) → identifica campos
3. **Validação** → analista revisa
4. **Submissão** → integra com entrada manual

**Formatos suportados:** PDF, PNG, JPG, JPEG, TIFF, BMP (max 10 MB)

Ver guia completo em [docs/document-processing.md](./docs/document-processing.md).

---

## 📡 Endpoints Principais

- Health: `GET /health`
- Decisao: `GET /api/credit-decisions/{requestId}`
- Intake de pedido:
  - `POST /api/credit-requests`
  - `GET /api/credit-requests`
  - `GET /api/credit-requests/{requestId}`
- Revisao humana:
  - `GET /api/human-review/queue`
  - `POST /api/human-review/queue`
  - `POST /api/human-review/decisions`
  - `POST /api/human-review/decisions/batch`
  - `GET /api/human-review/history`
- Auditoria:
  - `GET /api/audit-log`
  - `GET /api/audit-log/export/csv`
  - `GET /api/audit-log/export/json`

## Autenticacao e RBAC

Dois modos suportados via `Authentication:Mode`:

| Modo | Uso | API | Web |
|------|-----|-----|-----|
| `Development` | Local sem Entra (Identity, como KYC) | Bearer token assinado ou `dev` | `/Identity/Account/Login` |
| `Entra` | Producao (Microsoft Entra ID) | JWT Bearer | Cookie + OIDC |

### Modo Development (local)

- Web: login email/password em `/Identity/Account/Login` (utilizador seed: `Auth:AdminEmail` / `Auth:AdminPassword`, por defeito `admin@creditai.local` / `Admin@1234`)
- API: o Web propaga `access_token` assinado apos login; testes podem usar `Authorization: Bearer dev`
- Roles: `Analyst`, `Supervisor`, `Auditor`, `RiskValidator`, `AmlOfficer`, `Admin`

### Modo Entra (producao)

1. Registar **duas** app registrations no Entra ID:
   - **API** — expose scope `access_as_user`, app roles `Analyst`, `Supervisor`, `Auditor`
   - **Web (Blazor)** — redirect URI `https://{host}/signin-oidc`, permissao ao scope da API
2. Configurar variaveis (API e Web):

```
Authentication__Mode=Entra
Authentication__Authority=https://login.microsoftonline.com/{tenant-id}/v2.0
Authentication__Audience=api://creditai
Authentication__ClientId={web-client-id}
Authentication__ClientSecret={web-client-secret}
Authentication__ApiScope=api://creditai/access_as_user
```

3. Atribuir app roles aos utilizadores/grupos no Entra ID.

Politicas RBAC:

- `CreditRead`: `Analyst`, `Supervisor`, `Auditor`
- `CreditWrite`: `Analyst`, `Supervisor`
- `HumanReviewRead`: `Analyst`, `Supervisor`, `Auditor`
- `HumanReviewWrite`: `Analyst`, `Supervisor`
- `AuditRead`: `Auditor`, `Supervisor`

Rotas Web:

- Login: `/account/login`
- Logout: `/account/logout`

O Web propaga o `access_token` OIDC para a API (`Authorization: Bearer`).

## Comandos uteis

- Build: `dotnet build CreditAI.sln`
- Gate MRM: `dotnet run --project tools/CreditAI.MrmGate`
- Testes unitarios: `dotnet test tests/CreditAI.UnitTests`
- Testes (rapidos, sem Docker): `dotnet test tests/CreditAI.IntegrationTests --filter "Category!=Postgres"`
- Testes de arquitetura: `dotnet test tests/CreditAI.ArchitectureTests`
- Testes PostgreSQL (requer Docker): `dotnet test tests/CreditAI.IntegrationTests --filter "Category=Postgres"`
- Desligar base local: `docker compose down`
- Desligar e remover volume: `docker compose down -v`

## Homologacao institucional

Documentacao completa em [`docs/README.md`](docs/README.md).

```powershell
# Gerar dossier de evidencias (testes + MRM + exports API)
.\scripts\generate-homologation-evidence.ps1 -StartApp

# Screenshots UI (Playwright) + docx
.\scripts\run-homologation-full.ps1
```

| Documento | Descricao |
|-----------|-----------|
| [`docs/CHECKLIST_HOMOLOGACAO_CREDITAI.md`](docs/CHECKLIST_HOMOLOGACAO_CREDITAI.md) | Checklist regulatório F1–F5 |
| [`docs/E2E_HOMOLOGACAO.md`](docs/E2E_HOMOLOGACAO.md) | 12 cenários E2E + registo |
| [`docs/dossier/`](docs/dossier/README.md) | Evidências (.trx, JSON, logs) |
| [`docs/OPERACOES_E_HOMOLOGACAO.md`](docs/OPERACOES_E_HOMOLOGACAO.md) | Deploy + runbooks |

## Conformidade (F1–F5)

| Fase | Estado | Referencia |
|------|--------|------------|
| **F1** — Nucleo conforme (RGPD, Art. 22, human review, CRC no pipeline) | 100% logica | `docs/F1-completion-checklist.md` |
| **F2** — Model Risk (registry, gate MRM, model cards, ONNX) | 100% repo | `docs/F2-completion-checklist.md` |
| **F3** — AML + solvabilidade (sancoes, PEP/EDD, DSTI/LTI, UIF/goAML, CRC reporte) | 100% repo | `docs/F3-completion-checklist.md` |
| **F4** — Multi-segmento + narrativa (grounding, Ollama, open banking) | 100% repo | `docs/F4-completion-checklist.md` |
| **F5** — Competitivo (EWI, watchlist, export supervisor/CIRBE, dashboard risco) | 100% repo | `docs/F5-completion-checklist.md` |

Documentacao: `docs/compliance/`, `docs/architecture/ADR-001-llm-scoring-separation.md`.

Gate MRM local: `dotnet run --project tools/CreditAI.MrmGate`

## CI (Azure Pipelines)

O pipeline esta definido em `azure-pipelines.yml` (entrada) e `infra/azure-pipelines.yml` (template).

Stages:

1. **Build + gate MRM** — valida `ml/model_cards/*.md` via `CreditAI.MrmGate`
2. **Unit + architecture tests** — gate promocao, fronteira LLM/scoring/CRC
3. **Integration tests** — in-memory e stubs (sem Docker)
4. **PostgreSQL regulatory gates** — Testcontainers valida triggers `audit_log` append-only

Para ligar no Azure DevOps: criar pipeline apontando para `azure-pipelines.yml` na raiz do repositorio.

## Testes E2E (Playwright)

Projeto: `tests/CreditAI.E2ETests`

Requisitos: Docker (PostgreSQL via Testcontainers) + browsers Playwright.

```bash
dotnet build tests/CreditAI.E2ETests
pwsh tests/CreditAI.E2ETests/bin/Debug/net9.0/playwright.ps1 install chromium
dotnet test tests/CreditAI.E2ETests --filter "Category=E2E"
```

Cenarios cobertos:

- Login Identity (`/Identity/Account/Login`) e dashboard
- Submissao de pedido com envio para revisao humana
- Aprovacao na fila de revisao humana
