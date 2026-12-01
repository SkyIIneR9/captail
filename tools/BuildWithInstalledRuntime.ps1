[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$InstalledRoot,
    [string]$Dotnet = 'dotnet',
    [string]$Output = '',
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release'
)
$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (!$Output) { $Output = Join-Path $repo 'artifacts\custom-build' }
$InstalledRoot = (Resolve-Path -LiteralPath $InstalledRoot).Path
# Native sources are unchanged. Reuse binaries from the matching upstream build.
$version = (Get-Item (Join-Path $InstalledRoot 'Captail.exe')).VersionInfo.ProductVersion
if ($version -notlike '0.3.0*') { throw 'This build expects the Captail 0.3.0 native runtime.' }
foreach ($dir in @('runtime\obs\bin','runtime\mpv','runtime\ffmpeg',
    'native\ObsBridge\build\Release','native\ObsWinrt\build\Release','native\ProcessAudio\build\Release')) {
    New-Item -ItemType Directory -Force -Path (Join-Path $repo $dir) | Out-Null
}
Get-ChildItem -LiteralPath $InstalledRoot -File |
    Where-Object { ($_.Extension -eq '.dll' -and $_.Name -ne 'libmpv-2.dll' -and $_.Name -notlike '*_cor3.dll') -or $_.Name -like 'obs-*.exe' } |
    Copy-Item -Destination (Join-Path $repo 'runtime\obs\bin') -Force
Copy-Item -LiteralPath (Join-Path $InstalledRoot 'data'),(Join-Path $InstalledRoot 'obs-plugins') -Destination (Join-Path $repo 'runtime\obs') -Recurse -Force
Copy-Item -Path (Join-Path $InstalledRoot 'ffmpeg\*') -Destination (Join-Path $repo 'runtime\ffmpeg') -Force
foreach ($pair in @(
    @('libmpv-2.dll','runtime\mpv\libmpv-2.dll'),
    @('OBS_RUNTIME_VERSION','runtime\obs\VERSION'),
    @('OBS_RUNTIME_SHA256','runtime\obs\SOURCE_SHA256'),
    @('CaptailObsBridge.dll','native\ObsBridge\build\Release\CaptailObsBridge.dll'),
    @('libobs-winrt.dll','native\ObsWinrt\build\Release\libobs-winrt.dll'),
    @('obs-plugins\64bit\captail-process-audio.dll','native\ProcessAudio\build\Release\captail-process-audio.dll'))) {
    Copy-Item -LiteralPath (Join-Path $InstalledRoot $pair[0]) -Destination (Join-Path $repo $pair[1]) -Force
}
Push-Location $repo
try {
    & $Dotnet publish .\src\Captail\Captail.csproj -c $Configuration -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true "-p:NuGetLockFilePath=$repo\src\Captail\obj\installed-runtime.packages.lock.json" "-p:CustomAfterMicrosoftCommonTargets=$PSScriptRoot\InstalledNativeRuntime.targets" -o $Output
    if ($LASTEXITCODE -ne 0) { throw "Publish failed: $LASTEXITCODE" }
} finally { Pop-Location }
