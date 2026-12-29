#Requires -Version 7
<#
.SYNOPSIS
	Builds the installer, portable zip and update packages in artifacts\releases
.PARAMETER SkipDownload
	Do not download the previous release from GitHub. No delta package will be created.
#>
[CmdletBinding()]
Param(
	[String]$OutputPath = "$PSScriptRoot\artifacts\releases",
	[Switch]$SkipDownload
)

Set-StrictMode -version Latest
$ErrorActionPreference = "Stop"

$RepositoryUrl = "https://github.com/christianrondeau/GoToWindow"
$PublishPath = "$PSScriptRoot\artifacts\publish"

Function Invoke-Tool {
	Param([String]$Command, [String[]]$Arguments)

	& $Command @Arguments
	If ($LASTEXITCODE -ne 0) { Throw "'$Command $($Arguments[0..1] -join ' ')' failed with exit code $LASTEXITCODE" }
}

Push-Location $PSScriptRoot
Try {
	$Version = ([xml](Get-Content "Directory.Build.props")).SelectSingleNode("//Version").InnerText
	Write-Host "Building Go To Window $Version..." -ForegroundColor Green

	If (Select-String -Path "Releases\RELEASES" -SimpleMatch "/GoToWindow-$Version-full.nupkg" -Quiet) {
		Throw "Version $Version was already released. Use ChangeVersion.ps1 to change it."
	}

	Invoke-Tool dotnet @("tool", "restore")

	# ==================================== Publish

	If (Test-Path $PublishPath) { Remove-Item $PublishPath -Recurse -Force }

	# Self-contained, so that users do not have to install the .NET runtime
	Invoke-Tool dotnet @("publish", "GoToWindow\GoToWindow.csproj", "-c", "Release", "-r", "win-x64", "--self-contained", "-o", $PublishPath)

	# ==================================== Velopack

	If (-not $SkipDownload) {
		Write-Host "Downloading the previous release to create a delta package..."
		dotnet vpk download github --repoUrl $RepositoryUrl --outputDir $OutputPath
		If ($LASTEXITCODE -ne 0) { Write-Warning "Could not download the previous release: no delta package will be created." }
	}

	# The id must stay GoToWindow: it is the installation directory name, and it allows Setup.exe to replace Squirrel installations (0.7.4 and lower)
	Invoke-Tool dotnet @("vpk", "pack",
		"--packId", "GoToWindow",
		"--packVersion", $Version,
		"--packDir", $PublishPath,
		"--packTitle", "GoToWindow",
		"--packAuthors", "Christian Rondeau",
		"--mainExe", "GoToWindow.exe",
		"--runtime", "win-x64",
		"--icon", "GoToWindow\Resources\AppIcon.ico",
		"--splashImage", "GoToWindow.Setup\Loading.gif",
		"--shortcuts", "Desktop,StartMenu,Startup",
		"--outputDir", $OutputPath)

	# ==================================== Chocolatey

	$Checksum = (Get-FileHash "$OutputPath\GoToWindow-win-Setup.exe" -Algorithm SHA256).Hash

	If (Get-Command choco -ErrorAction SilentlyContinue) {
		$ChocolateyPath = "$PSScriptRoot\artifacts\chocolatey"
		If (Test-Path $ChocolateyPath) { Remove-Item $ChocolateyPath -Recurse -Force }
		Copy-Item "chocolatey" $ChocolateyPath -Recurse

		$InstallScript = "$ChocolateyPath\tools\chocolateyinstall.ps1"
		(Get-Content $InstallScript -Raw).Replace("__CHECKSUM__", $Checksum) | Set-Content $InstallScript -Encoding utf8BOM -NoNewline

		Invoke-Tool choco @("pack", "$ChocolateyPath\gotowindow.nuspec", "--outputdirectory", $ChocolateyPath)
	} Else {
		Write-Warning "Chocolatey is not installed: the Chocolatey package was not created."
	}

	Write-Host "Build $Version complete: $OutputPath" -ForegroundColor Green
} Finally {
	Pop-Location
}
