#Requires -RunAsAdministrator
$ErrorActionPreference = "Stop"

$Install = Join-Path $env:ProgramFiles "Pocket Archive"

Stop-Service -Name "PocketArchive" -ErrorAction SilentlyContinue
sc.exe delete PocketArchive | Out-Null

$Run = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
Remove-ItemProperty -Path $Run -Name "PocketArchiveTray" -ErrorAction SilentlyContinue

Get-Process "PocketArchive.Tray" -ErrorAction SilentlyContinue | Stop-Process -Force

if (Test-Path $Install) {
    Remove-Item $Install -Recurse -Force
}

Write-Host "Pocket Archive uninstalled."
Write-Host "Archive and ProgramData state were deliberately retained."
