# Pacote completo de homologação: evidências + UI Playwright + documentos Word
param(
    [switch]$SkipUi,
    [switch]$SkipDocx,
    [switch]$KeepAppRunning
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

Write-Host "=== 1/3 Evidencias automatizadas ===" -ForegroundColor Cyan
& (Join-Path $root "scripts\generate-homologation-evidence.ps1") -StartApp
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if (-not $SkipUi) {
    Write-Host "`n=== 2/3 Cenarios UI Playwright ===" -ForegroundColor Cyan
    $uiArgs = @()
    if ($KeepAppRunning) { $uiArgs += "-KeepAppRunning" }
    & (Join-Path $root "scripts\run-e2e-ui-homologation.ps1") @uiArgs
    if ($LASTEXITCODE -ne 0) {
        Write-Warning "UI E2E falhou parcialmente — ver registo em docs/dossier/09-e2e/"
    }
}

if (-not $SkipDocx) {
    Write-Host "`n=== 3/3 Documentos Word ===" -ForegroundColor Cyan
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

Write-Host "`nHomologacao completa." -ForegroundColor Green
Write-Host "  docs/dossier/     — evidencias" -ForegroundColor DarkGray
Write-Host "  docs/docx/        — documentos Word" -ForegroundColor DarkGray
