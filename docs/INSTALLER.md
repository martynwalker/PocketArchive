# Windows installer

The preferred distribution is the x64 WiX MSI, versioned through VERSION. Windows 10/11 x64 is the initial target. No separate .NET runtime is required by the self-contained executables. Packages are currently unsigned previews, not certified production backups.

## Installation and upgrades

Install the MSI normally or use msiexec /i with logging. Windows Installer requests elevation, registers Pocket Archive in Installed Apps, creates a Start Menu entry and registers the tray app for logon. The service runs automatically at boot as LocalService. Launch the tray from Start Menu after initial installation or upgrade; it is not started in the elevated installer session.

The stable UpgradeCode and MajorUpgrade scheduled after InstallInitialize cause Windows Installer to stop and remove the previous MSI's service and owned components before installing the new package. The tray is closed before replacement. Failed installation rolls back the MSI transaction. Untracked files are intentionally not recursively deleted: they might be user data. All package payload files must be explicitly tracked; the build rejects unexpected publish output. A failed rollback may require manual service restart; inspect Windows Installer logs.

For an earlier development PowerShell installation, the MSI refuses to take over an unmanaged service. Before migration, check that the archive is outside Program Files, back up configuration and archives, and use the original uninstall script only after verifying it will not remove user data. Reinstall with the MSI. The old scripts are development-only; do not mix installer types.

## Data and credentials

The MSI creates a protected ProgramData\PocketArchive directory for configuration, credentials, state, logs and (by default) Archive. Administrators, SYSTEM and LocalService have access; no ordinary-user read access to the credentials is intentionally granted. Existing data and state are not removed during MSI upgrade/uninstall. The application requests UAC approval when changing configuration or controlling the service. Use an administrator account for management. A custom archive folder must be a dedicated directory accessible to LocalService and the intended reader; grant those Windows ACLs explicitly. Explorer may request permission for the private default folder. Do not point it at the installation directory. Existing legacy archives and settings are not automatically moved. The original installer scripts do not set the same ACLs.

## Build and lifecycle verification

Run scripts/publish.ps1 and scripts/build-msi.ps1 on Windows with the .NET 8 SDK. WiX 5.0.2 and matching extensions are pinned; the build embeds the approved PA icon and the MIT licence. CI builds a synthetic previous MSI containing an obsolete-file fixture, an intentional failing upgrade and the candidate. On a disposable Windows runner it exercises install, rollback, successful upgrade and uninstall; it verifies that the obsolete MSI-owned file disappears, application binaries change, the service can start and is automatic, and archive/state/configuration/dummy credential bytes survive. No real Pocket credentials or transcripts are used. Interactive tray shutdown, Windows UAC/dialog usability, actual authentication, custom-directory ACLs, service crash recovery and actual data integrity still require real-machine acceptance tests.

CI uploads the candidate and SHA-256 only after the automated lifecycle test succeeds; the main-branch release job can publish one immutable unsigned prerelease per VERSION. Signing requires a trusted code-signing certificate and remains outstanding. The installer tests do not prove that the Pocket backup logic is reliable; keep another backup until verified against your account.
