# Builds a clean Release and writes dist\DropRate-<version>.zip with the game folder's layout:
#   mods/DropRate/DropRate.dll
#   mods/DropRate/README.txt
#   mods/DropRate/lang/*.json
# The zip is opened again afterwards and the script fails if it holds anything else.
#   powershell -File package.ps1 [-GameDir "D:\SteamLibrary\steamapps\common\Melvor Idle 2"]
param([string]$GameDir = 'C:\Program Files (x86)\Steam\steamapps\common\Melvor Idle 2')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$root = $PSScriptRoot
[xml]$csproj = Get-Content (Join-Path $root 'DropRate.csproj')
$version = ($csproj.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ } | Select-Object -First 1)
$build = Join-Path $env:TEMP 'DropRate-build'
if (Test-Path $build) { Remove-Item -Recurse -Force $build }

& dotnet build (Join-Path $root 'DropRate.csproj') -c Release -p:GameDir="$GameDir" -p:OutputPath="$build\"
if ($LASTEXITCODE -ne 0) { throw 'the build failed' }

$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null
$zip = Join-Path $dist "DropRate-$version.zip"
if (Test-Path $zip) { Remove-Item $zip }

# Entries are written one by one with forward slashes, so every unzip tool keeps the folders.
$files = [ordered]@{
    'mods/DropRate/DropRate.dll' = (Join-Path $build 'DropRate.dll')
    'mods/DropRate/README.txt'     = (Join-Path $root 'README.txt')
}
foreach ($lang in Get-ChildItem (Join-Path $root 'lang') -Filter '*.json' | Sort-Object Name) {
    $files["mods/DropRate/lang/$($lang.Name)"] = $lang.FullName
}
$stream = [IO.File]::Open($zip, [IO.FileMode]::Create)
$archive = New-Object IO.Compression.ZipArchive($stream, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($name in $files.Keys) {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $files[$name], $name, [IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
}
finally { $archive.Dispose(); $stream.Dispose() }

$check = [IO.Compression.ZipFile]::OpenRead($zip)
try { $entries = @($check.Entries | ForEach-Object { $_.FullName } | Sort-Object) }
finally { $check.Dispose() }
$expected = @($files.Keys | Sort-Object)
if (Compare-Object $entries $expected) { throw "the zip holds something unexpected: $($entries -join ', ')" }
Write-Host "Wrote $zip ($($entries.Count) files)"
