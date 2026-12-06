<#
.SYNOPSIS
    Builds Markpad's Windows installer with Velopack (PRD QUAL-5, docs/SDD.md section 12.9).

.DESCRIPTION
    Publishes Markpad self-contained and ReadyToRun for 64-bit Windows, so it runs where no .NET is installed and
    starts faster, then packs the published folder with Velopack's vpk, the version pinned in dotnet-tools.json.
    Velopack installs per user, with no administrator rights, into %LOCALAPPDATA%\MarkpadApp; the pack id is not
    "Markpad" because %LOCALAPPDATA%\Markpad holds Markpad's own data (the unsaved tabs among it), and uninstalling
    removes the install folder. The output folder gets MarkpadApp-win-Setup.exe, a portable zip, and the release
    files an update would need; phase 1 publishes no updates.

    Building needs what dotnet build needs: the .NET 10 SDK and Node.js on the PATH (README.md).

.PARAMETER Version
    The version to build, such as 1.0.0. It goes into the program and the installer.

.PARAMETER Output
    The folder the installer goes in. Defaults to artifacts\installer in the repository, which git ignores.

.EXAMPLE
    ./scripts/pack.ps1 -Version 1.0.0
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$')]
    [string] $Version,

    [string] $Output = (Join-Path (Split-Path $PSScriptRoot -Parent) 'artifacts\installer')
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$publish = Join-Path $root 'artifacts\publish'

function Invoke-Checked {
    param([string] $Step, [scriptblock] $Command)
    & $Command
    if ($LASTEXITCODE -ne 0) {
        throw "$Step failed with exit code $LASTEXITCODE."
    }
}

if (Test-Path $publish) {
    Remove-Item -Recurse -Force $publish
}

Push-Location $root
try {
    Invoke-Checked 'Restoring vpk' { dotnet tool restore }
    Invoke-Checked 'Publishing Markpad' {
        dotnet publish src/Markpad.Application.Desktop --configuration Release --runtime win-x64 --self-contained `
            -p:PublishReadyToRun=true -p:Version=$Version --output $publish
    }
    Invoke-Checked 'Packing the installer' {
        dotnet vpk --skip-updates pack --runtime win-x64 --packId MarkpadApp --packVersion $Version `
            --packTitle Markpad --packAuthors 'Matt Johnson' --packDir $publish --mainExe Markpad.exe `
            --shortcuts StartMenuRoot --outputDir $Output
    }
}
finally {
    Pop-Location
}

Write-Host "Markpad $Version is in $Output"
