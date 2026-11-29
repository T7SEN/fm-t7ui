# SPDX-License-Identifier: GPL-3.0-only
<#
.SYNOPSIS
Fails when T7UI.Core references BepInEx, Unity, Il2CppInterop, HarmonyX, the plugin or a game
assembly.

.DESCRIPTION
Checks two things:
1. The references the Core project declares, as MSBuild evaluates them, so anything imported
   from Directory.Build.props counts too.
2. The assembly references compiled into the built T7UI.Core.dll, which may name only .NET
   framework assemblies.
Build first (dotnet build -c Release). Exit code 0 means the boundary holds, 1 means it does
not.

.PARAMETER Configuration
The build configuration whose T7UI.Core.dll is checked.
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'src\T7UI.Core\T7UI.Core.csproj'
$assembly = Join-Path $repoRoot "src\T7UI.Core\bin\$Configuration\net6.0\T7UI.Core.dll"

# Names Core must never reference: the loader, Unity, interop, patching, the plugin, the game.
$forbidden = '^(BepInEx|UnityEngine|Unity\.|Il2Cpp|0Harmony|HarmonyX|MonoMod|Assembly-CSharp|FM\.|FMGame|SI\.|SIShared|T7UI$)'
# The only assemblies the built Core may reference: the .NET framework itself. Any other name,
# including a game interop assembly the list above does not know, breaks the boundary.
$allowed = '^(System(\..+)?|Microsoft\..+|netstandard|mscorlib)$'
$problems = New-Object 'System.Collections.Generic.List[string]'

function Get-ItemList($items, [string] $kind) {
    $property = $items.PSObject.Properties[$kind]
    if ($null -eq $property -or $null -eq $property.Value) {
        return @()
    }
    return @($property.Value)
}

# 1. Declared references.
$json = & dotnet msbuild $project -nologo -getItem:Reference -getItem:PackageReference -getItem:ProjectReference
if ($LASTEXITCODE -ne 0) {
    throw 'dotnet msbuild could not evaluate the Core project.'
}
$items = (($json -join "`n") | ConvertFrom-Json).Items
$declared = 0
foreach ($kind in @('Reference', 'PackageReference', 'ProjectReference')) {
    foreach ($item in (Get-ItemList $items $kind)) {
        $declared++
        $identity = [string] $item.Identity
        $name = $identity
        if ($kind -eq 'ProjectReference') {
            $name = [System.IO.Path]::GetFileNameWithoutExtension($identity)
        }
        if ($name -match $forbidden) {
            $problems.Add("Core project declares $kind '$identity'.")
        }
        # Core needs no assembly from a file path at all, so any HintPath is a problem, whichever
        # way its slashes lean.
        $hintProperty = $item.PSObject.Properties['HintPath']
        if ($null -ne $hintProperty -and -not [string]::IsNullOrWhiteSpace([string] $hintProperty.Value)) {
            $problems.Add("Core project references an assembly by file path: $($hintProperty.Value)")
        }
    }
}

# 2. Assembly references in the built DLL.
if (-not (Test-Path -LiteralPath $assembly -PathType Leaf)) {
    throw "Not built: $assembly. Run dotnet build -c $Configuration first."
}
$referenced = @()
if ($PSVersionTable.PSEdition -eq 'Core') {
    # Reads metadata only; nothing is loaded.
    $stream = [System.IO.File]::OpenRead($assembly)
    try {
        $peReader = New-Object System.Reflection.PortableExecutable.PEReader -ArgumentList $stream
        $metadata = [System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($peReader)
        foreach ($handle in $metadata.AssemblyReferences) {
            $reference = $metadata.GetAssemblyReference($handle)
            $referenced += $metadata.GetString($reference.Name)
        }
        $peReader.Dispose()
    }
    finally {
        $stream.Dispose()
    }
}
else {
    # Windows PowerShell 5.1 has no metadata reader; a reflection-only load runs no code.
    $loaded = [System.Reflection.Assembly]::ReflectionOnlyLoadFrom($assembly)
    $referenced = @($loaded.GetReferencedAssemblies() | ForEach-Object { $_.Name })
}
foreach ($name in $referenced) {
    if ($name -match $forbidden -or $name -notmatch $allowed) {
        $problems.Add("T7UI.Core.dll references assembly '$name'.")
    }
}

if ($problems.Count -gt 0) {
    foreach ($problem in $problems) {
        Write-Output "BOUNDARY: $problem"
    }
    Write-Output "Core boundary broken: $($problems.Count) problem(s)."
    exit 1
}
Write-Output "Core boundary holds: $declared declared reference(s) and $($referenced.Count) assembly reference(s) checked ($($referenced -join ', '))."
exit 0
