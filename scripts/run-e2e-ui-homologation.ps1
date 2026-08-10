# Starts API + Web and runs Playwright scenarios with screenshots in the dossier
param(
    [string]$WebUrl = "http://localhost:5188",
    [string]$ApiUrl = "https://localhost:7107",
    [switch]$SkipAppStart,
    [switch]$KeepAppRunning
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$stamp = Get-Date -Format "yyyyMMdd-HHmmss"
$env:E2E_STAMP = $stamp
$env:CREDITAI_WEB_URL = $WebUrl
$env:CREDITAI_E2E_EMAIL = "admin@creditai.local"

$appSettingsPath = Join-Path $root "src\CreditAI.Web\appsettings.json"
$configuredPassword = "ChangeMe@1234"
if (Test-Path $appSettingsPath) {
    try {
        $cfg = Get-Content $appSettingsPath -Raw | ConvertFrom-Json
        if ($cfg.Auth.AdminPassword) { $configuredPassword = $cfg.Auth.AdminPassword }
    } catch { }
}
$env:CREDITAI_E2E_PASSWORD = if ($env:CREDITAI_E2E_PASSWORD) { $env:CREDITAI_E2E_PASSWORD } else { $configuredPassword }

function Start-CreditAiWeb {
    param([string]$Url, [string]$Api)
    $psi = @{
        FilePath     = "dotnet"
        WorkingDirectory = $root
        ArgumentList = @("run", "--project", "src/CreditAI.Web", "--no-launch-profile", "--urls", $Url)
        PassThru     = $true
        WindowStyle  = "Hidden"
    }
    if ($PSVersionTable.PSVersion.Major -ge 7) {
        $psi["Environment"] = @{
            ASPNETCORE_ENVIRONMENT = "Development"
            Api__BaseUrl           = $Api
            Auth__AdminPassword    = $env:CREDITAI_E2E_PASSWORD
        }
    } else {
        $env:ASPNETCORE_ENVIRONMENT = "Development"
        $env:Api__BaseUrl = $Api
        $env:Auth__AdminPassword = $env:CREDITAI_E2E_PASSWORD
    }
    return Start-Process @psi
}

function Start-CreditAiApi {
    param([string]$Url)
    $apiUrls = "$Url;http://localhost:5248"
    $psi = @{
        FilePath     = "dotnet"
        WorkingDirectory = $root
        ArgumentList = @("run", "--project", "src/CreditAI.API", "--no-launch-profile", "--urls", $apiUrls)
        PassThru     = $true
        WindowStyle  = "Hidden"
    }
    if ($PSVersionTable.PSVersion.Major -ge 7) {
        $psi["Environment"] = @{ ASPNETCORE_ENVIRONMENT = "Development" }
    } else {
        $env:ASPNETCORE_ENVIRONMENT = "Development"
    }
    return Start-Process @psi
}

function Test-WebReady {
    try {
        $r = Invoke-WebRequest -Uri "$WebUrl/" -UseBasicParsing -TimeoutSec 5
        return $r.StatusCode -eq 200
    } catch { return $false }
}

function Test-ApiReady {
    $params = @{ Uri = "$ApiUrl/health"; UseBasicParsing = $true; TimeoutSec = 5 }
    if ($PSVersionTable.PSVersion.Major -ge 7) { $params.SkipCertificateCheck = $true }
    try {
        $r = Invoke-WebRequest @params
        return $r.StatusCode -eq 200
    } catch { return $false }
}

$apiProc = $null
$webProc = $null

if (-not $SkipAppStart) {
    if (-not (Test-ApiReady)) {
        Write-Host "Starting CreditAI.API at $ApiUrl ..." -ForegroundColor Cyan
        $apiProc = Start-CreditAiApi -Url $ApiUrl
    }
    if (-not (Test-WebReady)) {
        Write-Host "Starting CreditAI.Web at $WebUrl ..." -ForegroundColor Cyan
        $webProc = Start-CreditAiWeb -Url $WebUrl -Api $ApiUrl
    }

    $deadline = (Get-Date).AddSeconds(120)
    while ((Get-Date) -lt $deadline) {
        if ((Test-ApiReady) -and (Test-WebReady)) { break }
        Start-Sleep -Seconds 2
    }
    if (-not (Test-ApiReady)) { throw "API did not respond at $ApiUrl/health" }
    if (-not (Test-WebReady)) { throw "Web did not respond at $WebUrl" }
    Write-Host "API and Web OK." -ForegroundColor Green
} elseif (-not (Test-WebReady)) {
    throw "Web unavailable and -SkipAppStart is set."
}

$uiDir = Join-Path $root "scripts\e2e-ui"
Push-Location $uiDir
try {
    if (-not (Test-Path "node_modules/playwright")) {
        npm install --no-fund --no-audit 2>&1 | Write-Host
        npx playwright install chromium 2>&1 | Write-Host
    }
    node homologation-scenarios.mjs
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
} finally {
    Pop-Location
    if (-not $KeepAppRunning) {
        if ($webProc) { Stop-Process -Id $webProc.Id -Force -ErrorAction SilentlyContinue }
        if ($apiProc) { Stop-Process -Id $apiProc.Id -Force -ErrorAction SilentlyContinue }
        Write-Host "Services stopped." -ForegroundColor DarkGray
    } else {
        Write-Host "Web: $WebUrl · API: $ApiUrl" -ForegroundColor Green
    }
}

Write-Host "Done. See docs/dossier/09-e2e/UI_RECORD_$stamp.md" -ForegroundColor Green
