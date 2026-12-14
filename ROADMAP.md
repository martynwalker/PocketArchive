# Roadmap

## 0.1 — archival core

- Pocket Public API authentication
- paginated discovery
- Summary.md
- Transcript.md
- Metadata.json
- retained version history
- Windows Service
- tray controls
- configurable polling
- DPAPI-protected API key

## 0.2 — robustness

- hash manifest
- structured Windows Event Log output
- retry/backoff policy
- API rate-limit handling
- archive health report
- explicit last-success/last-failure status in tray UI

## 0.3 — professional Windows distribution

- PA branding embedded into executable and installer
- WiX-based installer
- clean in-place upgrade
- stop service/tray before replacement
- remove superseded application files before installing the new version
- preserve ProgramData, API credentials and archive files
- transactional rollback to previous binaries on failed upgrade
- Add/Remove Programs registration
- Start Menu entry
- signed installer
- GitHub Releases workflow
- versioned release artefacts
- optional portable mode

## Later

- optional audio archiving
- optional Pocket webhook accelerator
- configurable export templates
- SQLite state catalogue
- NAS/cloud mirror targets
