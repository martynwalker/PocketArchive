# Installer and upgrade behaviour

Pocket Archive treats upgrades as clean replacement installations.

## Upgrade sequence

1. Validate that the new service and tray payloads exist.
2. Create a temporary backup of the currently installed application binaries.
3. Stop the tray application.
4. Stop and remove the Windows service.
5. Remove the complete old application directory under Program Files.
6. Copy the new payload into a clean application directory.
7. Recreate the Windows service.
8. Restore the tray auto-start entry.
9. Start the service and verify it reaches the Running state.
10. Start the tray application.
11. Remove the temporary binary backup only after successful verification.

This deliberately avoids stale DLLs, executables or resources surviving an upgrade merely because the new package no longer contains them.

## Data that upgrades must preserve

The installer must never remove these during an upgrade:

- `%ProgramData%\PocketArchive\settings.json`
- encrypted Pocket API credentials
- synchronisation state
- logs
- the user's configured archive directory
- recording history

Uninstall also leaves ProgramData and archived recordings intact by default.

## Rollback

If installation fails after old binaries were removed, the installer attempts to restore the previous application directory and restart the previous service/tray version.

If rollback itself fails, the preserved backup directory is reported so recovery can be done manually.

## Production installer target

The PowerShell installer is the reference implementation for upgrade semantics.

The production installer should use a proper Windows installer technology and preserve the same guarantees:

- elevation through normal Windows installer mechanisms
- version detection
- service stop/start
- clean removal of superseded files
- rollback
- Start Menu entry
- Add/Remove Programs registration
- branded PA icon
- optional launch after installation
- upgrade without re-entering the API key
- uninstall that retains archive data unless the user explicitly elects to remove it

WiX Toolset is the preferred candidate for the signed MSI/bootstrapper release.
