# Architecture

Pocket Archive consists of three assemblies.

## PocketArchive.Core

Shared implementation:

- Pocket Public API client
- configuration model
- DPAPI secret store
- archive writer
- sync engine
- state catalogue

The first release uses a JSON state dictionary keyed by Pocket recording ID. It records the latest Pocket `updated_at` value and local archive path.

A later release can replace this with SQLite without changing the archive format.

## PocketArchive.Service

A .NET Worker Service hosted as a Windows Service.

Behaviour:

1. Starts automatically with Windows.
2. Loads configuration.
3. Waits until an API key and archive path are configured.
4. Lists Pocket recordings through the Public API.
5. Fetches details for unseen or changed recordings with transcript and summarisation data.
6. Archives current files and retains previous versions.
7. Repeats at the configured interval.
8. Performs full reconciliation so missed runs do not create holes.

A sync-request file allows the tray app to request an immediate run without exposing a network listener.

## PocketArchive.Tray

A WinForms tray application.

It does not perform backups itself. Closing the tray application does not stop the service.

## Failure model

API or network failures never mark a recording as backed up.

A changed recording is only committed to the state catalogue after the current files are written successfully.

Local deletion is deliberately outside the product scope.
