param([string]$Version = "")
$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
if (-not $Version) { $Version = (Get-Content (Join-Path $Root "VERSION") -Raw).Trim() }
$Out = Join-Path $Root "publish"
if (Test-Path $Out) { Remove-Item -LiteralPath $Out -Recurse -Force }
New-Item -ItemType Directory -Path $Out | Out-Null
foreach ($project in @("Service","Tray")) {
    dotnet publish (Join-Path $Root "src\PocketArchive.$project\PocketArchive.$project.csproj") -c Release -r win-x64 --self-contained true "-p:Version=$Version" -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false -o (Join-Path $Out $project)
    if ($LASTEXITCODE -ne 0) { throw "Publish failed: $project" }
}
Write-Host "Published to $Out"
