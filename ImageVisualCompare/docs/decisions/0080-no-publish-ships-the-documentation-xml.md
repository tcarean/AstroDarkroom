# 0080. No publish ships the documentation XML

Date: 2026-11-24
Status: accepted 2026-11-24

## Context

`Directory.Build.props` sets `GenerateDocumentationFile`, so that the compiler checks the XML
comments and `IDE0005` runs at build (ADR 0003, the kit's ADR 0035). The SDK then copies the two
files it writes, `ImageVisualCompare.Core.xml` and `ImageVisualCompare.Wpf.xml`, beside the
executable of a publish: the suite's bundle 0.9.0 carries them, and the review of 2026-11-13
(`docs/review/2026-11-13-code-review.md`, Cleanup) found no ADR or note that accepts it.
FlatCheck (its ADR 0059) and AstroPhotoAnalyzer (its ADR 0038) set
`PublishDocumentationFiles` false for the same files, and theirs are absent from the bundle.

## Decision

`PublishDocumentationFiles` is false in `Directory.Build.props`, beside
`GenerateDocumentationFile`. The build still writes the files and checks the comments; a publish
leaves them out. Measured on 2026-11-24 with the release's arguments (`-r win-x64
--self-contained`): 250 files before, 248 after, the two `.xml` the only difference.

## Alternatives rejected

- **Shipping them, with this ADR saying so.** Nothing reads them at run time; they would be two
  files in every copy of the program, and in the suite's bundle, that no user needs.

## Consequences

- A release of the suite gains nothing from ImageVisualCompare but its program.
- `docs/design/shell.md` says why the files exist and where they stay.

Source: Directory.Build.props; docs/review/2026-11-13-code-review.md (Cleanup).
