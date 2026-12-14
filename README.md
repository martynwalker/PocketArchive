# Pocket Archive

Pocket Archive is a Windows utility that keeps a local, durable archive of your Pocket recordings.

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

## Licence

MIT. See [LICENSE](LICENSE).
