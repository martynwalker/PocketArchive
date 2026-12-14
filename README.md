<p align="center">
  <img src="assets/pa-logo.svg" alt="Pocket Archive PA logo" width="180">
</p>

# Pocket Archive (PA)

Pocket Archive is a Windows utility that keeps a local, durable archive of your Pocket recordings.

The **PA** monogram is deliberate: Pocket Archive first, Personal Assistant if you are feeling generous.

It runs independently of ChatGPT and Pocket's retention window. A Windows Service polls the Pocket Public API, downloads new or changed recordings, and writes:

- `Summary.md`
- `Transcript.md`
- `Metadata.json`
- version history when a recording changes

A companion system-tray application controls the service and provides configuration, status, "Sync now", log access and quick access to the archive folder.

## Why this exists

A backup utility should not stop merely because nobody opened a notification. Pocket Archive is designed around the opposite rule: keep archiving unless the user explicitly stops it or a hard technical failure prevents access.

## Requirements

- Windows 10 or Windows 11
- .NET 8 Desktop Runtime, or self-contained published executables
- A Pocket Public API key (`pk_...`)

Pocket API documentation: https://docs.heypocketai.com/docs/api

## Archive layout

```text
Pocket Archive\
  2026\
    12\
      2026-12-14 0932 - Varnir meeting\
        Summary.md
        Transcript.md
        Metadata.json
        History\
          2026-12-14T10-05-30Z\
            Summary.md
            Transcript.md
            Metadata.json
```

Deleting a recording from Pocket does not delete the local archive.

## Windows installer (preview)

See [Releases](https://github.com/martynwalker/PocketArchive/releases) for tested unsigned x64 MSI previews when available. The installer registers the Windows service and Start Menu/tray startup, cleanly replaces MSI-owned binaries during upgrades, and retains your data. It runs without a separate .NET runtime. See [installer and migration instructions](docs/INSTALLER.md) before installing, especially if you used the earlier PowerShell scripts. The current preview must not be your only copy until a live Pocket sync has been verified.

## Archive location and folder access

On first setup, Pocket Archive recommends a dedicated `Pocket Archive` folder inside the signed-in user's actual Windows Documents folder (including OneDrive Known Folder redirection). Choose Change settings once to approve configuration and folder permissions. Viewing settings and opening the archive or logs then requires no elevation. Existing ProgramData archives can be copied and SHA-256 verified into Documents; the originals remain untouched. The API key, state and configuration stay private. Cloud backup depends on your own provider and locally available files; the service cannot rely on session-only mapped drives.

## Branding

The official mark is the rounded navy **PA** monogram with the gold archive tray. The approved PA icon is embedded in the executables and MSI and used by the tray. No external image service is required at runtime.

## Licence

MIT. See [LICENSE](LICENSE).
