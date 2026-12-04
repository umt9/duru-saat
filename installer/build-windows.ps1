param(
    [Parameter(Mandatory)]
    [string] $CompilerPath,
    [string] $DotNetPath = 'dotnet'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'windows-src\Flipqlo\Flipqlo.csproj'
$output = Join-Path $root 'artifacts'
$payload = Join-Path $output 'payload'
$portable = Join-Path $output 'portable'
$compiler = (Resolve-Path -LiteralPath $CompilerPath).Path
$version = ([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version

New-Item -ItemType Directory -Force -Path $output, $payload, $portable | Out-Null
& $DotNetPath publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o $payload
if ($LASTEXITCODE -ne 0) { throw "dotnet publish exited with $LASTEXITCODE" }

$assetsPath = Join-Path (Split-Path -Parent $project) 'obj\project.assets.json'
$assets = Get-Content -LiteralPath $assetsPath -Raw | ConvertFrom-Json
function Get-RuntimePackage([string] $name) {
    $dependency = $assets.project.frameworks.PSObject.Properties |
        ForEach-Object { $_.Value.downloadDependencies } |
        Where-Object name -EQ $name | Select-Object -First 1
    if (-not $dependency -or $dependency.version -notmatch '^\[([^,\]]+),\s*\1\]$') {
        throw "Exact runtime version missing from restore: $name"
    }
    $version = $Matches[1]
    $package = Join-Path $name.ToLowerInvariant() $version.ToLowerInvariant()
    foreach ($packageFolder in $assets.packageFolders.PSObject.Properties.Name) {
        $candidate = Join-Path $packageFolder $package
        if (Test-Path -LiteralPath $candidate -PathType Container) { return $candidate }
    }
    throw "Restored runtime package not found: $name"
}

$core = Get-RuntimePackage 'Microsoft.NETCore.App.Runtime.win-x64'
$desktop = Get-RuntimePackage 'Microsoft.WindowsDesktop.App.Runtime.win-x64'
Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination $payload -Force
Copy-Item -LiteralPath (Join-Path $core 'LICENSE.TXT') -Destination (Join-Path $payload 'dotnet-runtime-license.txt') -Force
Copy-Item -LiteralPath (Join-Path $core 'THIRD-PARTY-NOTICES.TXT') -Destination (Join-Path $payload 'dotnet-runtime-third-party-notices.txt') -Force
Copy-Item -LiteralPath (Join-Path $desktop 'LICENSE') -Destination (Join-Path $payload 'dotnet-desktop-license.txt') -Force

& $compiler "/DAppVersion=$version" "/DPayload=$payload" "/O$output" (Join-Path $PSScriptRoot 'DuruSaat.iss')
if ($LASTEXITCODE -ne 0) { throw "Inno Setup compiler exited with $LASTEXITCODE" }

$binary = Join-Path $payload 'Flipqlo.exe'
Copy-Item -LiteralPath $binary -Destination (Join-Path $portable 'Duru Saat Ayarlari.exe') -Force
Copy-Item -LiteralPath $binary -Destination (Join-Path $portable 'Flipqlo.scr') -Force
$licenses = Get-ChildItem -LiteralPath $payload -File | Where-Object { $_.Name -eq 'LICENSE' -or $_.Name -like 'dotnet-*.txt' }
$licenses | Copy-Item -Destination $portable -Force
Compress-Archive -Path (Join-Path $portable '*') -DestinationPath (Join-Path $output 'Duru-Saat-Windows-x64.zip') -Force
