# Runbook — Homologação técnica CreditAI

## 1. Base de dados

```powershell
$env:ConnectionStrings__CreditAiDatabase = "Host=...;Port=5432;Database=creditai;Username=...;Password=..."
dotnet ef database update --project src/CreditAI.Infrastructure --startup-project src/CreditAI.API
```

Confirmar trigger audit (PostgreSQL):

```sql
SELECT tgname FROM pg_trigger WHERE tgname LIKE '%audit%';
```

Teste imutabilidade (requer Docker):

```powershell
dotnet test tests/CreditAI.IntegrationTests --filter "Category=Postgres"
```

## 2. Arranque local

```powershell
# Terminal 1 — API
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project src/CreditAI.API --urls "https://localhost:7107;http://localhost:5248"

# Terminal 2 — Web
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project src/CreditAI.Web --urls "http://localhost:5188"
```

| URL | Descrição |
|-----|-----------|
| http://localhost:5188 | Web Blazor |
| http://localhost:5248/health | Health API |
| http://localhost:5248/redoc | Documentação API |
| http://localhost:5248/openapi/v1.json | OpenAPI |

Login Web: `admin@creditai.local` / `Auth:AdminPassword`  
API directa: `Authorization: Bearer dev`

## 3. Gate MRM

```powershell
dotnet run --project tools/CreditAI.MrmGate
```

Deve listar `OK model card producao:` para consumer, sme, corporate.

## 4. Testes automatizados

```powershell
dotnet test CreditAI.sln
dotnet test tests/CreditAI.IntegrationTests --filter "Category!=Postgres"
dotnet test tests/CreditAI.E2ETests --filter "Category=E2E"   # requer Docker + Playwright
```

Instalar Playwright (uma vez):

```powershell
dotnet build tests/CreditAI.E2ETests
pwsh tests/CreditAI.E2ETests/bin/Debug/net9.0/playwright.ps1 install chromium
```

## 5. Geração de evidências

```powershell
.\scripts\generate-homologation-evidence.ps1
.\scripts\generate-homologation-evidence.ps1 -StartApp -ApiUrl "http://localhost:5248"
```

## 6. Chamadas API de homologação

```powershell
$headers = @{ Authorization = "Bearer dev" }

# Usar HTTPS (HTTP redirecciona e perde o header Authorization)
Invoke-RestMethod -Uri "https://localhost:7107/api/ops/providers-health" -Headers $headers -SkipCertificateCheck

# Export supervisor
Invoke-RestMethod -Uri "https://localhost:7107/api/regulatory/supervisor-export" -Headers $headers -SkipCertificateCheck

# Export CIRBE
Invoke-RestMethod -Uri "https://localhost:7107/api/regulatory/cirbe-export" -Headers $headers -SkipCertificateCheck

# Audit log JSON
Invoke-WebRequest -Uri "https://localhost:7107/api/audit-log/export/json" -Headers $headers -SkipCertificateCheck -OutFile audit-export.json
```

## 7. Simular falha de integração

Criar pedido via Web ou API com finalidade contendo:

- `CRC-UNAVAILABLE`
- `PROVIDER-FAIL-Yapily`
- `WORLD-CHECK-UNAVAILABLE`

Depois: `/manual-data` → preencher → retomar pipeline.

## 8. CI (Azure Pipelines)

Pipeline: `azure-pipelines.yml` — build, MRM gate, unit, architecture, integration, Postgres, E2E.
