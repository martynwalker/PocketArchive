# Local file format

Each Pocket recording has one directory.

The directory name starts with recording time and includes a filesystem-safe title. The stable Pocket recording ID remains in `Metadata.json`.

## Summary.md

Contains a Markdown representation of Pocket's most recent available summarisation data.

## Transcript.md

Contains recording metadata followed by timestamped transcript segments.

## Metadata.json

Contains the full JSON object returned for the recording by the Pocket API.

## History

When Pocket's `updated_at` changes after a recording has already been archived, the previous current files are copied to a timestamped `History` directory before the new version replaces them.
