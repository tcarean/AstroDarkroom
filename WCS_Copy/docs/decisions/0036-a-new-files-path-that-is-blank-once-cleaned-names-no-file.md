# 0036. A new file's path that is blank once cleaned names no file

Date: 2026-11-23
Status: accepted 2026-11-23

## Context

The window takes a path without the whitespace around it and then without one pair of double
quotes around what is left (R-030), as File Explorer's "Copy as path" writes it, and gives the
run that cleaned path. `MainViewModel.CanCopy` tested the box's raw text, so `""` in the new
file's box turned Copy on, and the run, given an empty path, ended in a write error (CR-025 of
the review of 2026-11-16). The console had the same slip: `-o ""` from cmd, which passes an
empty argument, reached the copy and ended in the same write error, exit 1, where `-o` with no
value is R-002's usage error. Tests of 2026-11-23 showed both before the fix.

## Decision

The window tests the new file's path as the run takes it, through `Clean`: `""` and `"  "` leave
Copy off. The console refuses a value after `-o` that is empty or blank as it refuses one that
starts with a dash: `--output needs a file name.` on stderr, the usage, exit 2 (R-002, R-030).
The owner chose to fix the console too on 2026-11-23, the recommended option.

## Alternatives rejected

- **The window alone.** The entry named the window only, but the console's `-o ""` is the same
  forgotten name and ended in the same misleading line.
- **Leave it to the core's write error.** A blank name is a slip in typing the command, and the
  usage says what was meant; the write error names neither.

## Consequences

No new text: the console reuses `--output needs a file name.`, and the window's Copy simply stays
off.
Guarded by `MainViewModelTests.R030_ANewFilesPathOfQuotesAloneLeavesCopyOff`,
`OptionsTests.R002_Parse_OutputFollowedByABlankValue_Throws` and
`CopyWcsCliTests.R002_Run_OutputFollowedByAnEmptyValue_IsAUsageErrorAndWritesNothing`.
