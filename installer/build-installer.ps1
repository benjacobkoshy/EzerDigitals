<#
.SYNOPSIS
    Builds the Ezer Digitals installer: artifacts\installer\EzerDigitals-Setup.exe
.DESCRIPTION
    1. Runs the tests (skip with -SkipTests).
    2. Publishes the app as a self-contained, ReadyToRun win-x64 build, so shop PCs do not need .NET installed.
    3. Builds the MSI and wraps it in Setup.exe with WiX 5 (downloaded automatically as an MSBuild SDK).
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File installer\build-installer.ps1
#>
param(
    [switch] $SkipTests
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$publishDir = Join-Path $root 'artifacts\publish'
$installerDir = Join-Path $root 'artifacts\installer'

function Invoke-Step([string] $title, [scriptblock] $action) {
    Write-Host "`n=== $title ===" -ForegroundColor Cyan
    & $action
    if ($LASTEXITCODE -ne 0) { throw "$title failed (exit code $LASTEXITCODE)." }
}

Push-Location $root
try {
    if (-not $SkipTests) {
        Invoke-Step 'Running tests' { dotnet test --solution EzerDigitals.sln -c Release }
    }

    if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
    Invoke-Step 'Publishing the application' {
        dotnet publish src\EzerDigitals.App\EzerDigitals.App.csproj -c Release -r win-x64 --self-contained true `
            -p:PublishReadyToRun=true -p:DebugType=None -p:DebugSymbols=false -o $publishDir
    }

    Invoke-Step 'Building the installer' {
        dotnet build installer\EzerDigitals.Setup\EzerDigitals.Setup.wixproj -c Release "-p:AppPublishDir=$publishDir\"
    }

    $setup = Join-Path $installerDir 'EzerDigitals-Setup.exe'
    $size = '{0:N1} MB' -f ((Get-Item $setup).Length / 1MB)
    Write-Host "`nInstaller ready: $setup ($size)" -ForegroundColor Green
}
finally {
    Pop-Location
}
