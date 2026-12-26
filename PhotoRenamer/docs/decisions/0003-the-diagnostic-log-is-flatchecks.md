# 0003. The diagnostic log is FlatCheck's: NLog, configured in code, rolled at 1 MiB

Date: 2026-12-26
Status: accepted 2026-12-26

## Context

The owner asked for the same logging as FlatCheck. FlatCheck's ADR 0070 measured the choices:
NLog's plain file target lost 33 to 48 lines of 4000 with two processes writing at once,
`NLog.Targets.AtomicFile` none.

## Decision

`NLog` and `NLog.Targets.AtomicFile`, both 6.2.2, the version every tool of the repository ships,
configured in code as FlatCheck does: `log\PhotoRenamer.log` beside the program, 1 MiB a file, 5
files, `Debug` by default, `PHOTORENAMER_LOG` for another level. The packages enter
`Directory.Packages.props` with the code that uses them. One thing is PhotoRenamer's own: every
rename is one line at `Info` with both names.

## Alternatives rejected

- **A separate file listing the renames, left in the user's folder.** The log already has them,
  and a program that renames photos should not add files among them.

## Consequences

The log is also the way back after the window was closed: it holds both names of every photo
renamed, for as long as its five files last.
