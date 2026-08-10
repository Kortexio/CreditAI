# Runbook — CreditAI Technical Homologation

## 1. Database

```powershell
$env:ConnectionStrings__CreditAiDatabase = "Host=...;Port=5432;Database=creditai;Username=...;Password=..."
dotnet ef database update --project src/CreditAI.Infrastructure --startup-project src/CreditAI.API
```

Confirm audit trigger (PostgreSQL):

```sql
SELECT tgname FROM pg_trigger WHERE tgname LIKE '%audit%';
```

Immutability test (requires Docker):

```powershell
dotnet test tests/CreditAI.IntegrationTests --filter "Category=Postgres"
```

## 2. Local Startup

```powershell
# Terminal 1 — API
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project src/CreditAI.API --urls "https://localhost:7107;http://localhost:5248"

# Terminal 2 — Web
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project src/CreditAI.Web --urls "http://localhost:5188"
```

| URL | Description |
|-----|-----------|
| http://localhost:5188 | Blazor Web |
| http://localhost:5248/health | API Health |
| http://localhost:5248/redoc | API Documentation |
| http://localhost:5248/openapi/v1.json | OpenAPI |

Web login: `admin@creditai.local` / `Auth:AdminPassword`  
Direct API: `Authorization: Bearer dev`

## 3. MRM Gate

```powershell
dotnet run --project tools/CreditAI.MrmGate
```

Should list `OK model card producao:` for consumer, sme, corporate.

## 4. Automated Tests

```powershell
dotnet test CreditAI.sln
dotnet test tests/CreditAI.IntegrationTests --filter "Category!=Postgres"
dotnet test tests/CreditAI.E2ETests --filter "Category=E2E"   # requires Docker + Playwright
```

Install Playwright (once):

```powershell
dotnet build tests/CreditAI.E2ETests
pwsh tests/CreditAI.E2ETests/bin/Debug/net9.0/playwright.ps1 install chromium
```

## 5. Evidence Generation

```powershell
.\scripts\generate-homologation-evidence.ps1
.\scripts\generate-homologation-evidence.ps1 -StartApp -ApiUrl "http://localhost:5248"
```

## 6. Homologation API Calls

```powershell
$headers = @{ Authorization = "Bearer dev" }

# Use HTTPS (HTTP redirects and loses Authorization header)
Invoke-RestMethod -Uri "https://localhost:7107/api/ops/providers-health" -Headers $headers -SkipCertificateCheck

# Supervisor export
Invoke-RestMethod -Uri "https://localhost:7107/api/regulatory/supervisor-export" -Headers $headers -SkipCertificateCheck

# CIRBE export
Invoke-RestMethod -Uri "https://localhost:7107/api/regulatory/cirbe-export" -Headers $headers -SkipCertificateCheck

# Audit log JSON
Invoke-WebRequest -Uri "https://localhost:7107/api/audit-log/export/json" -Headers $headers -SkipCertificateCheck -OutFile audit-export.json
```

## 7. Simulate Integration Failure

Create request via Web or API with purpose containing:

- `CRC-UNAVAILABLE`
- `PROVIDER-FAIL-Yapily`
- `WORLD-CHECK-UNAVAILABLE`

Then: `/manual-data` → fill → resume pipeline.

## 8. CI (Azure Pipelines)

Pipeline: `azure-pipelines.yml` — build, MRM gate, unit, architecture, integration, Postgres, E2E.
