Set-StrictMode -version Latest
$ErrorActionPreference = "Stop"

$UpdateExe = "$env:LOCALAPPDATA\GoToWindow\Update.exe"

If (Test-Path $UpdateExe) {
	Write-Host "Uninstalling GoToWindow..." -ForegroundColor Green
	Start-Process $UpdateExe -ArgumentList "uninstall", "--silent" -Wait
	Write-Host "Uninstall complete" -ForegroundColor Green
} Else {
	Write-Host "GoToWindow is not installed" -ForegroundColor Green
}
