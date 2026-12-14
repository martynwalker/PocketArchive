#Requires -RunAsAdministrator
$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$Publish = Join-Path $Root "publish"
$Install = Join-Path $env:ProgramFiles "Pocket Archive"
$Data = Join-Path $env:ProgramData "PocketArchive"

if (-not (Test-Path (Join-Path $Publish "Service\PocketArchive.Service.exe"))) {
    throw "Published binaries were not found. Run scripts\publish.ps1 first."
}

New-Item -ItemType Directory -Force -Path $Install | Out-Null
New-Item -ItemType Directory -Force -Path $Data | Out-Null

Copy-Item (Join-Path $Publish "Service\*") $Install -Recurse -Force
Copy-Item (Join-Path $Publish "Tray\*") $Install -Recurse -Force

$ServiceExe = Join-Path $Install "PocketArchive.Service.exe"
$TrayExe = Join-Path $Install "PocketArchive.Tray.exe"

$existing = Get-Service -Name "PocketArchive" -ErrorAction SilentlyContinue
if ($existing) {
    Stop-Service -Name "PocketArchive" -ErrorAction SilentlyContinue
    sc.exe delete PocketArchive | Out-Null
    Start-Sleep -Seconds 2
}

sc.exe create PocketArchive binPath= "`"$ServiceExe`"" start= auto DisplayName= "Pocket Archive" | Out-Null
sc.exe description PocketArchive "Archives Pocket summaries and transcripts to local storage." | Out-Null
sc.exe failure PocketArchive reset= 86400 actions= restart/60000/restart/120000/restart/300000 | Out-Null

$Run = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
New-Item -Path $Run -Force | Out-Null
New-ItemProperty -Path $Run -Name "PocketArchiveTray" -Value "`"$TrayExe`"" -PropertyType String -Force | Out-Null

Start-Service PocketArchive
Start-Process $TrayExe

Write-Host "Pocket Archive installed."
Write-Host "Use the tray icon to configure the API key and archive folder."
