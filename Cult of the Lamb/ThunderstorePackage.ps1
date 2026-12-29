param(
    [Parameter(Mandatory)][string]$Stage,
    [Parameter(Mandatory)][string]$Plugin,
    [Parameter(Mandatory)][string]$Destination
)

$ErrorActionPreference = 'Stop'
$Stage = [IO.Path]::GetFullPath($Stage)
$libraries = Join-Path $PSScriptRoot 'libs\bepinex'
$cecil = Join-Path $libraries 'Mono.Cecil.dll'
Add-Type -Path $cecil
Add-Type -Path "$PSScriptRoot\ThunderstoreDependencies.cs" -ReferencedAssemblies $cecil, System.Core
$manifest = Get-Content -LiteralPath "$Stage\manifest.json" -Raw | ConvertFrom-Json
[ThunderstoreDependencies]::Check($Stage, (Get-Item -LiteralPath $Plugin).FullName, $manifest.dependencies, $libraries)

# Finish writing beside the destination before replacing a previous build.
[AppContext]::SetSwitch('Switch.System.IO.Compression.ZipFile.UseBackslash', $false)
Add-Type -AssemblyName System.IO.Compression.FileSystem
$tempZip = "$Destination.$([guid]::NewGuid()).tmp"
try {
    [IO.Compression.ZipFile]::CreateFromDirectory($Stage, $tempZip)
    if ([IO.File]::Exists($Destination)) {
        [IO.File]::Replace($tempZip, $Destination, [NullString]::Value)
    } else {
        [IO.File]::Move($tempZip, $Destination)
    }
} finally {
    [IO.File]::Delete($tempZip)
}
