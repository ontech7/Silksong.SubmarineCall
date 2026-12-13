param(
    [string]$SilksongDir
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'src/SubmarineCall/SubmarineCall.csproj'

$buildArgs = @('build', $project, '-c', 'Release', '-nologo')
if ($SilksongDir) { $buildArgs += "-p:SilksongDir=$SilksongDir" }
dotnet @buildArgs
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }

[xml]$csproj = Get-Content $project
$version = $csproj.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$dll = Join-Path $root 'src/SubmarineCall/bin/Release/net472/SubmarineCall.dll'

$dist = Join-Path $root 'dist'
$stage = Join-Path $dist 'stage'
$pluginDir = Join-Path $stage 'BepInEx/plugins/SubmarineCall'
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $pluginDir | Out-Null
Copy-Item $dll $pluginDir

$zip = Join-Path $dist "SubmarineCall-$version.zip"
Remove-Item $zip -Force -ErrorAction SilentlyContinue
Compress-Archive -Path (Join-Path $stage 'BepInEx') -DestinationPath $zip
Remove-Item $stage -Recurse -Force

Write-Host "Created $zip"
