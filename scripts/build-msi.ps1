param([string]$Version = "", [switch]$TestOld, [switch]$TestFail, [string]$Output = "")
$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
if (-not $Version) { $Version = (Get-Content (Join-Path $Root "VERSION") -Raw).Trim() }
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "MSI requires a three-part version." }
if (-not $Output) { $Output = Join-Path $Root "artifacts\PocketArchive-$Version-x64.msi" }
$Output = [IO.Path]::GetFullPath($Output)
New-Item -ItemType Directory -Force (Split-Path -Parent $Output) | Out-Null
$Payload = Join-Path $Root "publish"
foreach ($project in @("Service","Tray")) {
    $exe = Join-Path $Payload "$project\PocketArchive.$project.exe"
    if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Missing published executable: $exe" }
    $unexpected = @(Get-ChildItem (Join-Path $Payload $project) -File -Recurse | Where-Object { $_.FullName -ne $exe })
    if ($unexpected.Count) { throw "Unexpected payload files; package them explicitly: $unexpected" }
}
if ($TestOld) { Set-Content -LiteralPath (Join-Path $Payload "obsolete-test-file.dll") -Value "Installer-owned obsolete file fixture, not executable code." }
$license = Join-Path $Root "artifacts\MIT-license.rtf"
New-Item -ItemType Directory -Force (Split-Path -Parent $license) | Out-Null
$plain = Get-Content -LiteralPath (Join-Path $Root "LICENSE") -Raw
$escaped = $plain.Replace('\','\\').Replace('{','\{').Replace('}','\}').Replace([string][char]13,'').Replace([string][char]10,'\par ')
Set-Content -LiteralPath $license -Encoding ascii -Value ('{\rtf1\ansi\deff0{\fonttbl{\f0 Segoe UI;}}\f0\fs20 ' + $escaped + '}')
$tools = Join-Path $Root "artifacts\wix-tools"
$wix = Join-Path $tools "wix.exe"
if (-not (Test-Path $wix)) {
    dotnet tool install wix --version 5.0.2 --tool-path $tools
    if ($LASTEXITCODE -ne 0) { throw "WiX install failed: $LASTEXITCODE" }
}
foreach ($extension in @("WixToolset.UI.wixext","WixToolset.Util.wixext")) {
    & $wix extension add -g "$extension/5.0.2"
    if ($LASTEXITCODE -ne 0) { throw "WiX extension installation failed: $extension" }
}
$old = [int]$TestOld.IsPresent
$fail = [int]$TestFail.IsPresent
& $wix build (Join-Path $Root "installer\PocketArchive.wxs") -arch x64 -culture en-US -ext WixToolset.UI.wixext -ext WixToolset.Util.wixext -d "Version=$Version" -d "Payload=$Payload" -d "IconPath=$(Join-Path $Root 'assets\pa.ico')" -d "BannerPath=$(Join-Path $Root 'assets\installer-banner.png')" -d "DialogPath=$(Join-Path $Root 'assets\installer-dialog.png')" -d "LicensePath=$license" -d "TestOld=$old" -d "TestFail=$fail" -out $Output
if ($LASTEXITCODE -ne 0 -or -not (Test-Path $Output -PathType Leaf)) { throw "WiX build failed." }
Write-Host "Built $Output"
