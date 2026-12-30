<#
.SYNOPSIS
    Packs the built plugin into a zip and writes the Jellyfin plugin repository manifest for it.
.EXAMPLE
    ./scripts/package.ps1 -Version 1.1.0.0 -SourceUrl https://example.com/finnish-metadata_1.1.0.0.zip
#>
param(
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+\.\d+$')][string]$Version,
    # Where Jellyfin will download the zip from
    [Parameter(Mandatory)][string]$SourceUrl,
    [string]$Changelog = '',
    # Manifest of the previous release; its versions are kept so that users can still pick them
    [string]$PreviousManifest = '',
    [string]$OutputDir = 'publish'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$yaml = Get-Content (Join-Path $root 'build.yaml') -Raw

function Get-Field([string]$Name) {
    if ($yaml -match "(?m)^${Name}:[ ]*`"(.*)`"\s*$") { return $Matches[1] }
    if ($yaml -match "(?m)^${Name}:[ ]*>\r?\n((?:[ ]+.*(?:\r?\n|$))+)") { return ($Matches[1] -split '\r?\n' | ForEach-Object Trim | Where-Object { $_ }) -join ' ' }
    throw "build.yaml has no '$Name'"
}

$dllName = 'Jellyfin.Plugin.FinnishMetadata.dll'
$dll = Join-Path $root "Jellyfin.Plugin.FinnishMetadata/bin/Release/$(Get-Field framework)/$dllName"
$builtVersion = [Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString()
if ($builtVersion -ne $Version) { throw "The DLL has version $builtVersion, expected $Version. Build with -p:Version=$Version" }

$timestamp = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
$plugin = [ordered]@{
    guid = Get-Field guid
    name = Get-Field name
    description = Get-Field description
    overview = Get-Field overview
    owner = Get-Field owner
    category = Get-Field category
}

New-Item -ItemType Directory -Force $OutputDir | Out-Null
$meta = Join-Path $OutputDir 'meta.json'
($plugin + [ordered]@{
    version = $Version
    changelog = $Changelog
    targetAbi = Get-Field targetAbi
    timestamp = $timestamp
}) | ConvertTo-Json | Set-Content $meta

$zip = Join-Path $OutputDir ([IO.Path]::GetFileName(([uri]$SourceUrl).AbsolutePath))
Compress-Archive -Path $dll, $meta -DestinationPath $zip -Force
Remove-Item $meta

$versions = @([ordered]@{
    version = $Version
    changelog = $Changelog
    targetAbi = Get-Field targetAbi
    sourceUrl = $SourceUrl
    checksum = (Get-FileHash $zip -Algorithm MD5).Hash.ToLowerInvariant() # Jellyfin expects MD5
    timestamp = $timestamp
})
if ($PreviousManifest -and (Test-Path $PreviousManifest)) {
    $previous = @(Get-Content $PreviousManifest -Raw | ConvertFrom-Json)[0]
    $versions += @($previous.versions | Where-Object version -ne $Version)
}

$plugin.versions = $versions
ConvertTo-Json @($plugin) -Depth 5 -AsArray:$false | Set-Content (Join-Path $OutputDir 'manifest.json')
Get-ChildItem $OutputDir | Select-Object Name, Length
