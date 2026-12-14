#Requires -RunAsAdministrator
$ErrorActionPreference = "Stop"

$Install = Join-Path $env:ProgramFiles "Pocket Archive"
$ServiceName = "PocketArchive"

Get-Process "PocketArchive.Tray" -ErrorAction SilentlyContinue |
    Stop-Process -Force -ErrorAction SilentlyContinue

$service = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
if ($service) {
    if ($service.Status -ne "Stopped") {
        Stop-Service -Name $ServiceName -Force -ErrorAction SilentlyContinue
    }
    sc.exe delete $ServiceName | Out-Null
}

$Run = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
Remove-ItemProperty -Path $Run -Name "PocketArchiveTray" -ErrorAction SilentlyContinue

if (Test-Path $Install) {
    Remove-Item $Install -Recurse -Force
}

Write-Host "Pocket Archive application files were removed."
Write-Host "Archive data and %ProgramData%\PocketArchive were deliberately retained."
Write-Host "To remove those as well, delete them manually after confirming you no longer need them."
