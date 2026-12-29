$packageArgs = @{
  packageName    = 'GoToWindow'
  installerType  = 'exe'
  url            = 'https://github.com/christianrondeau/GoToWindow/releases/download/v0.8.0/GoToWindow-win-Setup.exe'
  checksumType   = 'sha256'
  checksum       = '__CHECKSUM__' # Set by Build.ps1
  silentArgs     = '--silent'
  validExitCodes = @(0)
}

Install-ChocolateyPackage @packageArgs
