$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$Out = Join-Path $Root "publish"

if (Test-Path $Out) { Remove-Item $Out -Recurse -Force }
New-Item -ItemType Directory -Path $Out | Out-Null

dotnet publish (Join-Path $Root "src\PocketArchive.Service\PocketArchive.Service.csproj") `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -o (Join-Path $Out "Service")

dotnet publish (Join-Path $Root "src\PocketArchive.Tray\PocketArchive.Tray.csproj") `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -o (Join-Path $Out "Tray")

Write-Host "Published to $Out"
