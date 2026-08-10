# CreditAI — generates homologation evidence: tests + MRM gate + API exports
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
    "10-security"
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
            "ERROR: $($_.Exception.Message)"
        )
        return $false
    }
}

Write-Host "=== Build ===" -ForegroundColor Cyan
dotnet build CreditAI.sln -v q
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "=== MRM gate ===" -ForegroundColor Cyan
$mrmLog = Join-Path $dossier "02-model-risk\mrm-gate-$stamp.log"
dotnet run --project tools/CreditAI.MrmGate -v q 2>&1 | Tee-Object -FilePath $mrmLog
$mrmExit = $LASTEXITCODE

$testExit = 0
if (-not $SkipTests) {
    Write-Host "=== Automated tests (full solution) ===" -ForegroundColor Cyan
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
    Write-Host "=== Starting CreditAI.API ===" -ForegroundColor Cyan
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
    if (-not $apiReady) { Write-Warning "API did not respond at $ApiUrl/health" }
}

if ($apiReady) {
    Write-Host "=== API exports ===" -ForegroundColor Cyan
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
        Save-ContentFile -Path (Join-Path $e2eDir "http-health-error-$stamp.txt") -Content "ERROR: $($_.Exception.Message)"
    }

    try {
        $openApiParams = @{ Uri = "$ApiUrl/openapi/v1.json"; UseBasicParsing = $true; TimeoutSec = 30 }
        if ($PSVersionTable.PSVersion.Major -ge 7) { $openApiParams.SkipCertificateCheck = $true }
        $openapi = Invoke-WebRequest @openApiParams
        Save-ContentFile -Path (Join-Path $e2eDir "http-openapi-$stamp.json") -Content $openapi.Content
    } catch {
        Save-ContentFile -Path (Join-Path $e2eDir "http-openapi-error-$stamp.txt") -Content "ERROR: $($_.Exception.Message)"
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
        Save-ContentFile -Path (Join-Path $auditDir "audit-export-error-$stamp.txt") -Content "ERROR audit: $($_.Exception.Message)"
    }

    if ($appProc -and -not $KeepAppRunning) {
        Stop-Process -Id $appProc.Id -Force -ErrorAction SilentlyContinue
        Write-Host "API stopped." -ForegroundColor DarkGray
    } elseif ($appProc) {
        Write-Host "API still running at $ApiUrl (PID $($appProc.Id))." -ForegroundColor Green
    }
} else {
    Write-Warning "API unavailable at $ApiUrl — HTTP exports skipped. Use -StartApp or start the API manually."
}

$registro = @"
# Automated homologation record — $stamp

## Execution

| Item | Value |
|------|-------|
| Date | $(Get-Date -Format o) |
| Repository | CreditAI |
| API | $ApiUrl |
| API available | $(if ($apiReady) { 'Yes' } else { 'No' }) |
| Tests exit code | $testExit |
| MRM gate exit code | $mrmExit |

## Generated artifacts

| Item | Path |
|------|------|
| Test results (trx) | docs/dossier/09-e2e/test-results-$stamp.trx |
| MRM gate | docs/dossier/02-model-risk/mrm-gate-$stamp.log |
| Health | docs/dossier/09-e2e/http-health-$stamp.txt |
| OpenAPI | docs/dossier/09-e2e/http-openapi-$stamp.json |
| Integration health | docs/dossier/09-e2e/providers-health-$stamp.* |
| Supervisor export | docs/dossier/07-regulatory-exports/supervisor-export-$stamp.* |
| CIRBE export | docs/dossier/07-regulatory-exports/cirbe-export-$stamp.* |
| Audit export | docs/dossier/06-audit/audit-export-$stamp.json |

## Scenarios covered by automated tests

| # | Scenario | Tests / evidence |
|---|----------|------------------|
| 1 | GDPR (RGPD) intake | F1ComplianceTests |
| 2 | Art. 22 | CreditProcessCompletionTests, F1ComplianceTests |
| 3 | Human review | E2E Playwright (requires Docker) |
| 4 | AML sanctions | PipelineAmlSolvencyTests |
| 5 | Solvency | PipelineAmlSolvencyTests, OpenBankingPipelineTests |
| 6 | Model Risk MRM | F2CompletionTests, mrm-gate-$stamp.log |
| 7 | Narrative grounding | F4CompletionTests, NarrativeGroundingTests |
| 8 | Manual entry | ManualDataEntryTests |
| 9 | EWI / watchlist | F5CompletionTests, EarlyWarningMonitoringTests |
| 10 | Regulatory exports | SupervisorExportTests, JSON exports |
| 11 | Append-only audit | AuditLogChainTests, audit-export JSON |
| 12 | Operational health | OperationalHealthAndCirbeTests, health/providers |

## Next manual steps

1. Execute E2E UI scenarios — see docs/E2E_HOMOLOGATION.md
2. Capture screenshots → corresponding dossier folders
3. Fill pen test → docs/dossier/10-security/
4. Sign table in docs/E2E_HOMOLOGATION.md §Execution Log

---
_Generated by scripts/generate-homologation-evidence.ps1_
"@

$registroPath = Join-Path $dossier "09-e2e\EXECUTION_RECORD_$stamp.md"
Save-ContentFile -Path $registroPath -Content $registro

Write-Host ""
Write-Host "Evidence under docs/dossier/" -ForegroundColor Green
Write-Host "Record: docs/dossier/09-e2e/EXECUTION_RECORD_$stamp.md" -ForegroundColor Green

if ($mrmExit -ne 0) { exit $mrmExit }
if ($testExit -ne 0) { exit $testExit }
