# Full homologation package: evidence + Playwright UI + Word docs
param(
    [switch]$SkipUi,
    [switch]$SkipDocx,
    [switch]$KeepAppRunning
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

Write-Host "=== 1/3 Automated evidence ===" -ForegroundColor Cyan
& (Join-Path $root "scripts\generate-homologation-evidence.ps1") -StartApp
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if (-not $SkipUi) {
    Write-Host "`n=== 2/3 Playwright UI scenarios ===" -ForegroundColor Cyan
    $uiArgs = @()
    if ($KeepAppRunning) { $uiArgs += "-KeepAppRunning" }
    & (Join-Path $root "scripts\run-e2e-ui-homologation.ps1") @uiArgs
    if ($LASTEXITCODE -ne 0) {
        Write-Warning "UI E2E failed partially — see records in docs/dossier/09-e2e/"
    }
}

if (-not $SkipDocx) {
    Write-Host "`n=== 3/3 Word documents ===" -ForegroundColor Cyan
    Push-Location (Join-Path $root "scripts\generate-docx-docs")
    try {
        if (-not (Test-Path "node_modules/docx")) {
            npm install --no-fund --no-audit 2>&1 | Write-Host
        }
        npm run generate
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    } finally {
        Pop-Location
    }
}

Write-Host "`nHomologation complete." -ForegroundColor Green
Write-Host "  docs/dossier/     — evidence" -ForegroundColor DarkGray
Write-Host "  docs/docx/        — Word documents" -ForegroundColor DarkGray
