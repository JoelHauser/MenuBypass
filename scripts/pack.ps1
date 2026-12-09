<#
.SYNOPSIS
    Builds Menu Bypass and zips it.

.DESCRIPTION
    Run this through PowerShell, not Bash: Bash mangles 'H:\SPT5.X' into 'H:SPT5.X'.

.PARAMETER SPTPath
    The SPT 5 install root. Defaults to H:\SPT5.X.

.PARAMETER Install
    Also copy the built plugin into the install's BepInEx\plugins.

.EXAMPLE
    scripts\pack.ps1
    scripts\pack.ps1 -SPTPath H:\SPT5.X -Install
#>
param(
    [string]$SPTPath = "H:\SPT5.X",
    [switch]$Install
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$plugin = Join-Path $root 'src\MenuBypass\MenuBypass.csproj'

if (-not (Test-Path (Join-Path $SPTPath 'BepInEx\interop\Assembly-CSharp.dll'))) {
    throw "SPTPath '$SPTPath' is not an SPT 5 install root (no BepInEx\interop\Assembly-CSharp.dll; launch SPT 5 once first)."
}

# ---------------------------------------------------------------- version agreement
# The version lives in two places and they have to agree, or an install silently ships a DLL
# whose logged version is a lie.
$csprojVersion = ([xml](Get-Content $plugin)).Project.PropertyGroup.Version | Where-Object { $_ }
$sourceVersion = (Select-String -Path (Join-Path $root 'src\MenuBypass\Plugin.cs') `
        -Pattern 'PluginVersion\s*=\s*"([^"]+)"').Matches[0].Groups[1].Value

if ($csprojVersion -ne $sourceVersion) {
    throw "Version mismatch: csproj says '$csprojVersion', Plugin.PluginVersion says '$sourceVersion'."
}
Write-Host "Version $csprojVersion" -ForegroundColor Cyan

# ---------------------------------------------------------------- build
Write-Host 'Building...' -ForegroundColor Cyan
dotnet build $plugin -c Release "-p:SPTPath=$SPTPath" -p:DeployToSPT=false --nologo
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }


# ---------------------------------------------------------------- zip
# Plugin only (no README in release zips). Entries are written by hand with forward slashes:
# PowerShell 5.1's Compress-Archive writes backslashes, which some extractors turn into file names.
$built = Join-Path $root 'src\MenuBypass\bin\Release\MenuBypass.dll'
$zip = Join-Path $root "releases\MenuBypass_V$csprojVersion-SPT5.0.zip"
New-Item -ItemType Directory -Force -Path (Join-Path $root 'releases') | Out-Null
if (Test-Path $zip) { Remove-Item $zip -Force }
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::Open($zip, [System.IO.Compression.ZipArchiveMode]::Create)
try {
    [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $built, 'BepInEx/plugins/MenuBypass.dll', [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
}
finally { $archive.Dispose() }
Write-Host "Packed $zip" -ForegroundColor Green

# ---------------------------------------------------------------- install
if ($Install) {
    if (Get-Process EscapeFromTarkov -ErrorAction SilentlyContinue) { throw 'EFT is running - not installing.' }
    $dest = Join-Path $SPTPath 'BepInEx\plugins'
    Copy-Item $built $dest -Force
    Write-Host "Installed to $dest" -ForegroundColor Green
}
