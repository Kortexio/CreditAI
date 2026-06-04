# Gera evidências de homologação CreditAI: testes + gate MRM + exports API
param(
    [string]$ApiUrl = "https://localhost:7107",
    [switch]$StartApp,
    [switch]$KeepAppRunning,
    [switch]$SkipTests
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$stamp = Get-Date -Format "yyyyMMdd-HHmmss"
$dossier = Join-Path $root "docs\dossier"
$folders = @(
    "01-pipeline-core",
    "02-model-risk",
    "03-aml-solvency",
    "04-narrative-ai",
    "05-monitoring",
    "06-audit",
    "07-regulatory-exports",
    "08-manual-data",
    "09-e2e",
    "10-seguranca"
)
foreach ($sub in $folders) {
    New-Item -ItemType Directory -Force -Path (Join-Path $dossier $sub) | Out-Null
}

function Save-ContentFile {
    param([string]$Path, [string]$Content)
    $Content | Set-Content -Path $Path -Encoding UTF8
}

function Save-JsonFile {
    param([string]$Path, $Object)
    ($Object | ConvertTo-Json -Depth 20) | Set-Content -Path $Path -Encoding UTF8
}

function Invoke-ApiGet {
    param([string]$RelativePath, [string]$OutDir, [string]$FilePrefix)
    $uri = "$ApiUrl$RelativePath"
    $headers = @{ Authorization = "Bearer dev" }
    $iwrParams = @{
        Uri             = $uri
        Headers         = $headers
        UseBasicParsing = $true
        TimeoutSec      = 60
    }
    if ($PSVersionTable.PSVersion.Major -ge 7) {
        $iwrParams.SkipCertificateCheck = $true
    }
    try {
        $r = Invoke-WebRequest @iwrParams
        $ext = if ($RelativePath -match '\.json$') { "json" } else { "txt" }
        $body = $r.Content
        if ($ext -eq "json" -and $body) {
            try { $body = ($body | ConvertFrom-Json | ConvertTo-Json -Depth 20) } catch { }
        }
        Save-ContentFile -Path (Join-Path $OutDir "$FilePrefix-$stamp.$ext") -Content @(
            "GET $uri",
            "Status: $($r.StatusCode)",
            "",
            $body
        )
        return $true
    } catch {
        Save-ContentFile -Path (Join-Path $OutDir "$FilePrefix-error-$stamp.txt") -Content @(
            "GET $uri",
            "ERRO: $($_.Exception.Message)"
        )
        return $false
    }
}

Write-Host "=== Build ===" -ForegroundColor Cyan
dotnet build CreditAI.sln -v q
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "=== Gate MRM ===" -ForegroundColor Cyan
$mrmLog = Join-Path $dossier "02-model-risk\mrm-gate-$stamp.log"
dotnet run --project tools/CreditAI.MrmGate -v q 2>&1 | Tee-Object -FilePath $mrmLog
$mrmExit = $LASTEXITCODE

$testExit = 0
if (-not $SkipTests) {
    Write-Host "=== Testes automatizados (solução completa) ===" -ForegroundColor Cyan
    $trxPath = Join-Path $dossier "09-e2e\test-results-$stamp.trx"
    dotnet test CreditAI.sln --logger "trx;LogFileName=$trxPath" -v n --no-build
    if ($LASTEXITCODE -ne 0) { $testExit = $LASTEXITCODE }
}

$appProc = $null
$apiReady = $false
$iwrHealthParams = @{ Uri = "$ApiUrl/health"; UseBasicParsing = $true; TimeoutSec = 3 }
if ($PSVersionTable.PSVersion.Major -ge 7) { $iwrHealthParams.SkipCertificateCheck = $true }
try {
    $h = Invoke-WebRequest @iwrHealthParams
    if ($h.StatusCode -eq 200) { $apiReady = $true }
} catch { }

if (-not $apiReady -and $StartApp) {
    Write-Host "=== Arrancar CreditAI.API ===" -ForegroundColor Cyan
    $env:ASPNETCORE_ENVIRONMENT = "Development"
    $appUrls = if ($ApiUrl.StartsWith("https")) { "$ApiUrl;http://localhost:5248" } else { $ApiUrl }
    $appProc = Start-Process -FilePath "dotnet" -WorkingDirectory $root -ArgumentList @(
        "run", "--project", "src/CreditAI.API", "--no-launch-profile", "--urls", $appUrls
    ) -PassThru -WindowStyle Hidden

    $deadline = (Get-Date).AddSeconds(120)
    while ((Get-Date) -lt $deadline) {
        try {
            $h = Invoke-WebRequest @iwrHealthParams
            if ($h.StatusCode -eq 200) { $apiReady = $true; break }
        } catch { Start-Sleep -Seconds 2 }
    }
    if (-not $apiReady) { Write-Warning "API nao respondeu em $ApiUrl/health" }
}

if ($apiReady) {
    Write-Host "=== Exports API ===" -ForegroundColor Cyan
    $e2eDir = Join-Path $dossier "09-e2e"
    $auditDir = Join-Path $dossier "06-audit"
    $regDir = Join-Path $dossier "07-regulatory-exports"

    try {
        $healthParams = @{ Uri = "$ApiUrl/health"; UseBasicParsing = $true; TimeoutSec = 15 }
        if ($PSVersionTable.PSVersion.Major -ge 7) { $healthParams.SkipCertificateCheck = $true }
        $health = Invoke-WebRequest @healthParams
        Save-ContentFile -Path (Join-Path $e2eDir "http-health-$stamp.txt") -Content @(
            "GET $ApiUrl/health", "Status: $($health.StatusCode)", "", $health.Content
        )
    } catch {
        Save-ContentFile -Path (Join-Path $e2eDir "http-health-error-$stamp.txt") -Content "ERRO: $($_.Exception.Message)"
    }

    try {
        $openApiParams = @{ Uri = "$ApiUrl/openapi/v1.json"; UseBasicParsing = $true; TimeoutSec = 30 }
        if ($PSVersionTable.PSVersion.Major -ge 7) { $openApiParams.SkipCertificateCheck = $true }
        $openapi = Invoke-WebRequest @openApiParams
        Save-ContentFile -Path (Join-Path $e2eDir "http-openapi-$stamp.json") -Content $openapi.Content
    } catch {
        Save-ContentFile -Path (Join-Path $e2eDir "http-openapi-error-$stamp.txt") -Content "ERRO: $($_.Exception.Message)"
    }

    Invoke-ApiGet -RelativePath "/api/ops/providers-health" -OutDir $e2eDir -FilePrefix "providers-health" | Out-Null
    Invoke-ApiGet -RelativePath "/api/regulatory/supervisor-export" -OutDir $regDir -FilePrefix "supervisor-export" | Out-Null
    Invoke-ApiGet -RelativePath "/api/regulatory/cirbe-export" -OutDir $regDir -FilePrefix "cirbe-export" | Out-Null

    try {
        $auditUri = "$ApiUrl/api/audit-log/export/json"
        $auditParams = @{
            Uri             = $auditUri
            Headers         = @{ Authorization = "Bearer dev" }
            UseBasicParsing = $true
            TimeoutSec      = 120
        }
        if ($PSVersionTable.PSVersion.Major -ge 7) { $auditParams.SkipCertificateCheck = $true }
        $audit = Invoke-WebRequest @auditParams
        $auditPath = Join-Path $auditDir "audit-export-$stamp.json"
        $audit.Content | Set-Content -Path $auditPath -Encoding UTF8
    } catch {
        Save-ContentFile -Path (Join-Path $auditDir "audit-export-error-$stamp.txt") -Content "ERRO audit: $($_.Exception.Message)"
    }

    if ($appProc -and -not $KeepAppRunning) {
        Stop-Process -Id $appProc.Id -Force -ErrorAction SilentlyContinue
        Write-Host "API encerrada." -ForegroundColor DarkGray
    } elseif ($appProc) {
        Write-Host "API continua em $ApiUrl (PID $($appProc.Id))." -ForegroundColor Green
    }
} else {
    Write-Warning "API indisponivel em $ApiUrl — exports HTTP omitidos. Use -StartApp ou arranque a API manualmente."
}

# Resumo testes por projecto
$testSummary = @()
if (-not $SkipTests) {
    $testSummary = @(
        "| Projeto | Ficheiro trx/log |",
        "|---------|------------------|",
        "| Solução completa | docs/dossier/09-e2e/test-results-$stamp.trx |"
    )
}

$registro = @"
# Registo de homologação automatizado — $stamp

## Execução

| Item | Valor |
|------|-------|
| Data | $(Get-Date -Format o) |
| Repositório | CreditAI |
| API | $ApiUrl |
| API disponível | $(if ($apiReady) { 'Sim' } else { 'Não' }) |
| Exit code testes | $testExit |
| Exit code MRM gate | $mrmExit |

## Artefactos gerados

| Item | Caminho |
|------|---------|
| Resultados testes (trx) | docs/dossier/09-e2e/test-results-$stamp.trx |
| Gate MRM | docs/dossier/02-model-risk/mrm-gate-$stamp.log |
| Health | docs/dossier/09-e2e/http-health-$stamp.txt |
| OpenAPI | docs/dossier/09-e2e/http-openapi-$stamp.json |
| Saúde integrações | docs/dossier/09-e2e/providers-health-$stamp.* |
| Export supervisor | docs/dossier/07-regulatory-exports/supervisor-export-$stamp.* |
| Export CIRBE | docs/dossier/07-regulatory-exports/cirbe-export-$stamp.* |
| Export audit | docs/dossier/06-audit/audit-export-$stamp.json |

## Cenários cobertos por testes automatizados

| # | Cenário | Testes / evidência |
|---|---------|-------------------|
| 1 | Intake RGPD | F1ComplianceTests |
| 2 | Art. 22 | CreditProcessCompletionTests, F1ComplianceTests |
| 3 | Human review | E2E Playwright (requer Docker) |
| 4 | AML sanções | PipelineAmlSolvencyTests |
| 5 | Solvabilidade | PipelineAmlSolvencyTests, OpenBankingPipelineTests |
| 6 | Model Risk MRM | F2CompletionTests, mrm-gate-$stamp.log |
| 7 | Narrativa grounding | F4CompletionTests, NarrativeGroundingTests |
| 8 | Entrada manual | ManualDataEntryTests |
| 9 | EWI / watchlist | F5CompletionTests, EarlyWarningMonitoringTests |
| 10 | Exports regulatórios | SupervisorExportTests, exports JSON |
| 11 | Audit append-only | AuditLogChainTests, audit-export JSON |
| 12 | Saúde operacional | OperationalHealthAndCirbeTests, health/providers |

## Próximos passos manuais

1. Executar cenários E2E UI — ver docs/E2E_HOMOLOGACAO.md
2. Capturar screenshots → pastas dossier correspondentes
3. Preencher pen test → docs/dossier/10-seguranca/
4. Assinar tabela em docs/E2E_HOMOLOGACAO.md §Registo

---
_Gerado por scripts/generate-homologation-evidence.ps1_
"@

$registroPath = Join-Path $dossier "09-e2e\REGISTO_EXECUCAO_$stamp.md"
Save-ContentFile -Path $registroPath -Content $registro

Write-Host ""
Write-Host "Evidencias em docs/dossier/" -ForegroundColor Green
Write-Host "Registo: docs/dossier/09-e2e/REGISTO_EXECUCAO_$stamp.md" -ForegroundColor Green

if ($mrmExit -ne 0) { exit $mrmExit }
if ($testExit -ne 0) { exit $testExit }
