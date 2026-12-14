#Requires -RunAsAdministrator
param([Parameter(Mandatory)][string]$OldMsi, [Parameter(Mandatory)][string]$NewMsi, [Parameter(Mandatory)][string]$FailMsi)
$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
$Logs = Join-Path $Root "artifacts\installer-tests"
New-Item -ItemType Directory -Force $Logs | Out-Null
$Install = Join-Path $env:ProgramFiles "Pocket Archive"
$Data = Join-Path $env:ProgramData "PocketArchive"
$Archive = Join-Path $Data "Archive"
if ((Get-Service PocketArchive -ErrorAction SilentlyContinue) -or (Test-Path $Data) -or (Test-Path $Install)) { throw "Use a clean disposable Windows test machine." }
function Invoke-Msi([string]$Action, [string]$Msi, [string]$Name, [bool]$MustFail = $false) {
    $path = (Resolve-Path -LiteralPath $Msi).Path
    $log = Join-Path $Logs "$Name.log"
    $p = Start-Process msiexec.exe -ArgumentList @($Action, ('"' + $path + '"'), '/qn', '/norestart', '/L*v', ('"' + $log + '"')) -Wait -PassThru
    if ($MustFail) {
        if ($p.ExitCode -ne 1603) { throw "$Name expected 1603, got $($p.ExitCode)." }
        if (-not (Select-String -LiteralPath $log -SimpleMatch "Intentional upgrade rollback test." -Quiet)) { throw "Expected deliberate rollback trigger absent." }
    } elseif ($p.ExitCode -ne 0) { throw "$Name returned $($p.ExitCode). See $log" }
}
function Assert-Running {
    $s = Get-Service PocketArchive
    $s.WaitForStatus([System.ServiceProcess.ServiceControllerStatus]::Running, [TimeSpan]::FromSeconds(30))
    if ((Get-CimInstance Win32_Service -Filter "Name='PocketArchive'").StartMode -ne "Auto") { throw "Service must start with Windows." }
}
function Assert-File([string]$Path, [string]$Hash) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw "File missing: $Path" }
    if ((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $Hash) { throw "File changed: $Path" }
}
function Assert-Data { foreach ($key in $checks.Keys) { Assert-File $key $checks[$key] } }
Invoke-Msi '/i' $OldMsi '01-install-old'
Assert-Running
$obsolete = Join-Path $Install "obsolete-test-file.dll"
if (-not (Test-Path $obsolete)) { throw "Obsolete file fixture absent." }
$oldExe = Join-Path $Install "PocketArchive.Service.exe"
$oldHash = (Get-FileHash $oldExe).Hash
Stop-Service PocketArchive
(Get-Service PocketArchive).WaitForStatus('Stopped',[TimeSpan]::FromSeconds(30))
New-Item -ItemType Directory -Force $Archive | Out-Null
$summary = Join-Path $Archive "Summary.md"
$transcript = Join-Path $Archive "Transcript.md"
$state = Join-Path $Data "state.json"
$config = Join-Path $Data "settings.json"
$keyfile = Join-Path $Data "api-key.dat"
Set-Content $summary "Test summary - preserve"
Set-Content $transcript "Test transcript - preserve"
Set-Content $state '{}'
@{ ArchiveRoot=$Archive; PollMinutes=15; KeepHistory=$true; RequestTimeoutSeconds=60 } | ConvertTo-Json | Set-Content $config
# Dummy credential bytes; no live Pocket credentials or API calls.
[IO.File]::WriteAllBytes($keyfile,[byte[]](21,38,55,72))
$checks = @{}
foreach ($p in @($summary,$transcript,$state,$config,$keyfile)) { $checks[$p] = (Get-FileHash $p).Hash }
Start-Service PocketArchive
Assert-Running
Invoke-Msi '/i' $FailMsi '02-intentional-rollback' $true
Assert-File $oldExe $oldHash
if (-not (Test-Path $obsolete)) { throw "Rollback failed to restore obsolete fixture." }
Assert-Data
if ((Get-Service PocketArchive).Status -ne 'Running') { Start-Service PocketArchive }
Assert-Running
Invoke-Msi '/i' $NewMsi '03-upgrade'
Assert-Running
if (Test-Path $obsolete) { throw "Obsolete application file survived the upgrade." }
Assert-Data
if ((Get-FileHash $oldExe).Hash -eq $oldHash) { throw "Service executable did not change version." }
Invoke-Msi '/x' $NewMsi '04-uninstall'
if (Get-Service PocketArchive -ErrorAction SilentlyContinue) { throw "Service survived uninstall." }
if (Test-Path $oldExe) { throw "Service executable survived uninstall." }
if (Test-Path (Join-Path $Install "PocketArchive.Tray.exe")) { throw "Tray executable survived uninstall." }
Assert-Data
"PASS: install, rollback, upgrade, obsolete-file removal, service startup, uninstall and fixture preservation." | Set-Content (Join-Path $Logs "result.txt")
