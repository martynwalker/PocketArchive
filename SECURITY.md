# Security

## API keys

Pocket API keys must not be committed to the repository or stored in plain text.

Pocket Archive stores the key using Windows Data Protection API (DPAPI), machine scope, in `%ProgramData%\PocketArchive`.

The installation directory and ProgramData directory should be protected with normal Windows ACLs.

## Reporting vulnerabilities

Please report security-sensitive issues privately to the repository owner rather than opening a public issue containing credentials or exploit details.

## No telemetry

Pocket Archive is intended to operate without analytics or telemetry.
