# Installs a test version, and builds a newer one to try the update.
# Versions are changed in tracked files: revert them once done.
Set-StrictMode -version Latest
$ErrorActionPreference = "Stop"

$Output = "$PSScriptRoot\artifacts\debug-installer"

& "$PSScriptRoot\CleanUpInstalls.ps1"
If (Test-Path $Output) { Remove-Item $Output -Recurse -Force }

& "$PSScriptRoot\ChangeVersion.ps1" -Version 0.1.7
& "$PSScriptRoot\Build.ps1" -OutputPath $Output -SkipDownload
Start-Process "$Output\GoToWindow-win-Setup.exe" -Wait

& "$PSScriptRoot\ChangeVersion.ps1" -Version 0.1.8
& "$PSScriptRoot\Build.ps1" -OutputPath $Output -SkipDownload

Write-Host "Exit GoToWindow, then try the update using:" -ForegroundColor Green
Write-Host "& `"$env:LOCALAPPDATA\GoToWindow\current\GoToWindow.exe`" -updateUrl `"$Output`""
