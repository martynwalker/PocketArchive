#Requires -RunAsAdministrator
$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$Publish = Join-Path $Root "publish"
$Install = Join-Path $env:ProgramFiles "Pocket Archive"
$Data = Join-Path $env:ProgramData "PocketArchive"
$ServiceName = "PocketArchive"
$BackupRoot = Join-Path $env:ProgramData "PocketArchive\InstallerBackup"
$Backup = Join-Path $BackupRoot (Get-Date -Format "yyyyMMdd-HHmmss")

$ServiceSource = Join-Path $Publish "Service"
$TraySource = Join-Path $Publish "Tray"
$ServiceSourceExe = Join-Path $ServiceSource "PocketArchive.Service.exe"
$TraySourceExe = Join-Path $TraySource "PocketArchive.Tray.exe"

if (-not (Test-Path $ServiceSourceExe)) {
    throw "Published service binaries were not found. Run scripts\publish.ps1 first."
}

if (-not (Test-Path $TraySourceExe)) {
    throw "Published tray binaries were not found. Run scripts\publish.ps1 first."
}

New-Item -ItemType Directory -Force -Path $Data | Out-Null
New-Item -ItemType Directory -Force -Path $BackupRoot | Out-Null

function Stop-PocketArchive {
    Get-Process "PocketArchive.Tray" -ErrorAction SilentlyContinue |
        Stop-Process -Force -ErrorAction SilentlyContinue

    $service = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
    if ($service) {
        if ($service.Status -ne "Stopped") {
            Stop-Service -Name $ServiceName -Force -ErrorAction SilentlyContinue
            $service.WaitForStatus("Stopped", (New-TimeSpan -Seconds 30))
        }

        sc.exe delete $ServiceName | Out-Null

        for ($i = 0; $i -lt 30; $i++) {
            if (-not (Get-Service -Name $ServiceName -ErrorAction SilentlyContinue)) {
                break
            }
            Start-Sleep -Seconds 1
        }
    }
}

function Install-NewPayload {
    if (Test-Path $Install) {
        Remove-Item $Install -Recurse -Force
    }

    New-Item -ItemType Directory -Force -Path $Install | Out-Null

    Copy-Item (Join-Path $ServiceSource "*") $Install -Recurse -Force
    Copy-Item (Join-Path $TraySource "*") $Install -Recurse -Force

    $ServiceExe = Join-Path $Install "PocketArchive.Service.exe"
    $TrayExe = Join-Path $Install "PocketArchive.Tray.exe"

    if (-not (Test-Path $ServiceExe)) {
        throw "Service executable was not installed."
    }

    if (-not (Test-Path $TrayExe)) {
        throw "Tray executable was not installed."
    }

    sc.exe create $ServiceName binPath= "`"$ServiceExe`"" start= auto DisplayName= "Pocket Archive" | Out-Null
    sc.exe description $ServiceName "Archives Pocket summaries and transcripts to local storage." | Out-Null
    sc.exe failure $ServiceName reset= 86400 actions= restart/60000/restart/120000/restart/300000 | Out-Null

    $Run = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
    New-Item -Path $Run -Force | Out-Null
    New-ItemProperty -Path $Run -Name "PocketArchiveTray" -Value "`"$TrayExe`"" -PropertyType String -Force | Out-Null

    Start-Service $ServiceName
    (Get-Service -Name $ServiceName).WaitForStatus("Running", (New-TimeSpan -Seconds 30))

    Start-Process $TrayExe
}

$hadExistingInstall = Test-Path $Install

try {
    if ($hadExistingInstall) {
        New-Item -ItemType Directory -Force -Path $Backup | Out-Null
        Copy-Item (Join-Path $Install "*") $Backup -Recurse -Force
    }

    Stop-PocketArchive
    Install-NewPayload

    Write-Host "Pocket Archive installed successfully."
    Write-Host "Existing configuration and archive data were preserved."
    Write-Host "Previous application binaries were removed before the new version was installed."

    if ($hadExistingInstall -and (Test-Path $Backup)) {
        Remove-Item $Backup -Recurse -Force
    }
}
catch {
    Write-Error "Pocket Archive installation failed: $($_.Exception.Message)"

    try {
        Stop-PocketArchive

        if ($hadExistingInstall -and (Test-Path $Backup)) {
            if (Test-Path $Install) {
                Remove-Item $Install -Recurse -Force
            }

            New-Item -ItemType Directory -Force -Path $Install | Out-Null
            Copy-Item (Join-Path $Backup "*") $Install -Recurse -Force

            $OldServiceExe = Join-Path $Install "PocketArchive.Service.exe"
            $OldTrayExe = Join-Path $Install "PocketArchive.Tray.exe"

            if (Test-Path $OldServiceExe) {
                sc.exe create $ServiceName binPath= "`"$OldServiceExe`"" start= auto DisplayName= "Pocket Archive" | Out-Null
                sc.exe description $ServiceName "Archives Pocket summaries and transcripts to local storage." | Out-Null
                Start-Service $ServiceName
            }

            if (Test-Path $OldTrayExe) {
                Start-Process $OldTrayExe
            }

            Write-Warning "The previous Pocket Archive binaries were restored."
        }
    }
    catch {
        Write-Warning "Automatic rollback also failed: $($_.Exception.Message)"
        Write-Warning "The preserved backup is at: $Backup"
    }

    throw
}
