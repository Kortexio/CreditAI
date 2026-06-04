# Operações e Homologação — CreditAI

> Documento unificado: deploy, runbooks, testes E2E, checklists e dossier de evidências.

---

## 1. Deploy local

### 1.1 Pré-requisitos

- .NET SDK 9.0
- PostgreSQL (local Docker ou remoto)
- Opcional: Docker Desktop (testes Postgres/E2E), Ollama GPU

### 1.2 Base de dados

```powershell
docker compose up -d   # PostgreSQL local opcional
# ou usar BD remota em ConnectionStrings__CreditAiDatabase
```

Migrations aplicadas automaticamente no startup da API e Web.

### 1.3 Arranque

```powershell
dotnet run --project src/CreditAI.API
dotnet run --project src/CreditAI.Web
```

### 1.4 Verificação pós-deploy

| Verificação | URL |
|-------------|-----|
| Web | http://localhost:5188 |
| Health | GET /health |
| ReDoc | /redoc (Development) |
| Login | /Identity/Account/Login |

---

## 2. Homologação técnica

### 2.1 Sequência recomendada

1. `dotnet build CreditAI.sln`
2. `dotnet run --project tools/CreditAI.MrmGate`
3. `dotnet test CreditAI.sln`
4. `.\scripts\generate-homologation-evidence.ps1 -StartApp`
5. Executar cenários manuais — [E2E_HOMOLOGACAO.md](E2E_HOMOLOGACAO.md)
6. Preencher [CHECKLIST_HOMOLOGACAO_CREDITAI.md](CHECKLIST_HOMOLOGACAO_CREDITAI.md)
7. Pen test → [SECURITY_PEN_TEST_CHECKLIST.md](SECURITY_PEN_TEST_CHECKLIST.md)

### 2.2 Documentos de homologação

| Documento | Ficheiro |
|-----------|----------|
| Checklist | [CHECKLIST_HOMOLOGACAO_CREDITAI.md](CHECKLIST_HOMOLOGACAO_CREDITAI.md) |
| Cenários E2E | [E2E_HOMOLOGACAO.md](E2E_HOMOLOGACAO.md) |
| Runbook técnico | [HOMOLOGACAO_RUNBOOK.md](HOMOLOGACAO_RUNBOOK.md) |
| Matriz requisitos | [MATRIZ_REQUISITOS_INSTITUCIONAIS.md](MATRIZ_REQUISITOS_INSTITUCIONAIS.md) |
| Pen test | [SECURITY_PEN_TEST_CHECKLIST.md](SECURITY_PEN_TEST_CHECKLIST.md) |

---

## 3. CI (Azure Pipelines)

Ficheiro: `azure-pipelines.yml`

Stages: Build + MRM gate → Unit + Architecture → Integration → Postgres (Testcontainers) → E2E Playwright.

---

## 4. Dossier de evidências

Estrutura em [dossier/README.md](dossier/README.md):

```
docs/dossier/
  01-pipeline-core/      → F1, intake, human review, Art. 22
  02-model-risk/         → MRM gate, model cards, drift
  03-aml-solvency/       → AML, solvabilidade, goAML
  04-narrative-ai/       → grounding, Ollama
  05-monitoring/         → EWI, watchlist
  06-audit/              → export audit, imutabilidade
  07-regulatory-exports/ → supervisor, CIRBE, CRC
  08-manual-data/        → entrada manual contingência
  09-e2e/                → .trx, health, OpenAPI, registos
  10-seguranca/          → pen test
```

Gerar automaticamente:

```powershell
.\scripts\generate-homologation-evidence.ps1
.\scripts\run-e2e-ui-homologation.ps1
.\scripts\run-homologation-full.ps1
cd scripts/generate-docx-docs && npm install && npm run generate
```

---

## 5. Dependências produção (fora do repo)

| Integração | Responsável institucional |
|------------|---------------------------|
| BPnet CRC mTLS | Equipa integração banco |
| World-Check API | Compliance / TI |
| Yapily open banking | Digital banking |
| Portal UIF goAML | Compliance AML |
| CIRBE ibérica | Risco crédito |
| Ollama GPU interno | Infraestrutura IA |
| Entra ID app registrations | IAM |
| Azure Key Vault | Cloud platform |

---

## 6. Contactos homologação

| Papel | Responsável | Data |
|-------|-------------|------|
| Compliance | | |
| Model validation | | |
| CISO / pen test | | |
| DPO (DPIA) | | |
