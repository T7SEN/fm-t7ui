# SPDX-License-Identifier: GPL-3.0-only
<#
.SYNOPSIS
Builds T7UI and copies it into the game's BepInEx plugins folder for a dev test.

.DESCRIPTION
Refuses to run while the game (fm.exe) is running, and checks again just before copying.
Copies only T7UI.dll, T7UI.Core.dll and their .pdb files into
<Install>\BepInEx\plugins\T7UI\, creating that folder. It writes nothing else in the install
and deletes nothing. To remove a dev build, delete that folder by hand.

.PARAMETER Install
The game folder that holds fm.exe and BepInEx. Defaults to the FM27_INSTALL environment
variable, then to D:\Games\Football Manager 27\Content, the install on the test machine.

.PARAMETER Configuration
The build configuration. Release by default, so a dev test runs what a release would ship.
#>
[CmdletBinding()]
param(
    [string] $Install = $(if ($env:FM27_INSTALL) { $env:FM27_INSTALL } else { 'D:\Games\Football Manager 27\Content' }),

    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Assert-GameClosed {
    $running = @(Get-Process -Name 'fm' -ErrorAction SilentlyContinue)
    if ($running.Count -gt 0) {
        throw 'FM27 (fm.exe) is running. Close the game, then run this script again.'
    }
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'src\T7UI\T7UI.csproj'
$outputDir = Join-Path $repoRoot "src\T7UI\bin\$Configuration\net6.0"
$files = @('T7UI.dll', 'T7UI.pdb', 'T7UI.Core.dll', 'T7UI.Core.pdb')

Assert-GameClosed

# Resolve a relative -Install against the current PowerShell location (GetFullPath alone would
# use the process folder). A trailing backslash would break the quoted MSBuild property below.
$installFull = $PSCmdlet.GetUnresolvedProviderPathFromPSPath($Install).TrimEnd('\')
$pluginsDir = Join-Path $installFull 'BepInEx\plugins'
if (-not (Test-Path -LiteralPath $pluginsDir -PathType Container)) {
    throw "No BepInEx\plugins folder under '$installFull'. Check -Install or FM27_INSTALL."
}
$destination = [System.IO.Path]::GetFullPath((Join-Path $pluginsDir 'T7UI'))

& dotnet build $project -c $Configuration --nologo "-p:FM27Install=$installFull"
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build failed with exit code $LASTEXITCODE."
}

foreach ($name in $files) {
    $source = Join-Path $outputDir $name
    if (-not (Test-Path -LiteralPath $source -PathType Leaf)) {
        throw "Build output missing: $source"
    }
}

# The build takes a while; the game may have started in the meantime.
Assert-GameClosed

if (-not (Test-Path -LiteralPath $destination -PathType Container)) {
    New-Item -ItemType Directory -Path $destination | Out-Null
    Write-Output "Created $destination"
}

foreach ($name in $files) {
    $source = Join-Path $outputDir $name
    $target = [System.IO.Path]::GetFullPath((Join-Path $destination $name))
    # String comparison with -ne ignores case, as Windows paths do.
    if ([System.IO.Path]::GetDirectoryName($target) -ne $destination) {
        throw "Refusing to write outside $destination : $target"
    }
    Copy-Item -LiteralPath $source -Destination $target -Force
    Write-Output "Copied $name to $target"
}
