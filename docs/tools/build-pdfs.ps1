<#
  Builds PDF (and HTML) versions of the documents in docs\owner and docs\developer into artifacts\docs.
  Requires the .NET 10 SDK and Microsoft Edge (used to print the PDFs).
  Usage:  powershell -ExecutionPolicy Bypass -File docs\tools\build-pdfs.ps1
#>
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
Push-Location $root
try {
    dotnet run docs\tools\build-pdfs.cs
    if ($LASTEXITCODE -ne 0) { throw "Building the documents failed (exit code $LASTEXITCODE)." }
    Write-Host "Documents written to $(Join-Path $root 'artifacts\docs')"
}
finally {
    Pop-Location
}
