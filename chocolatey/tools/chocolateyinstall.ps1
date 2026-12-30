$packageArgs = @{
  packageName    = 'GoToWindow'
  installerType  = 'exe'
  url            = 'https://github.com/christianrondeau/GoToWindow/releases/download/v0.9.0/GoToWindow-win-Setup.exe'
  checksumType   = 'sha256'
  checksum       = '__CHECKSUM__' # Set by Build.ps1
  silentArgs     = '--silent'
  validExitCodes = @(0)
}

Install-ChocolateyPackage @packageArgs

# Silent installations do not start the application. Using explorer, so it does not run as an administrator like Chocolatey.
$executable = Join-Path $env:LOCALAPPDATA 'GoToWindow\current\GoToWindow.exe'
if (Test-Path $executable) { Start-Process explorer.exe "`"$executable`"" }
