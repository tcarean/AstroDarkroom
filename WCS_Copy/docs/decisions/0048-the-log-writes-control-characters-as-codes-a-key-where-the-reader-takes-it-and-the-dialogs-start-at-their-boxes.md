# 0048. The log writes control characters as codes and a key where the reader takes it, and the dialogs start at their boxes

Date: 2026-11-25
Status: accepted 2026-11-25

## Context

The last twelve entries of the Cleanup section of the review of 2026-11-16 (ADR 0017) held five
with more than one reasonable answer.

A path or a text given to the tool reached the log as given, so a line break in one split the
line, the rest of it without its time or level. Measured on 2026-11-25 with the Release console,
a line break in a source, a destination, a new file, an option and a `--lang` value: the first
line, the request, the two read refusals, the write's Debug line, each of its 114 Trace card
lines, the failed write and both console refusals split.

A card's control characters and bytes above 0x7F are written `\xNN` (ADR 0010), its backslash as
itself, so a card holding the text `\x00` read as an escaped NUL. None of the 4,874 FITS primary
headers under `E:\Photografie` held a backslash on 2026-11-25.

A read line's keys were written with the text after `= ` in columns 9 and 10, or else the text
from column 9, so `NAXIS1  =100` was logged `NAXIS1==100` and `NAXIS1    = 100` `NAXIS1== 100`,
while the reader (`FitsHeader.GetInt`, `GetString`) takes the value after the card's first `=`
and reads 100. None of those headers held such a card.

The new file's Browse dialog always started beside the destination, whatever the new file's box
held, and the three dialogs took a box's text as typed, so a quoted path proposed no folder.

The note's paragraph on a crash described the console's, measured on 2026-10-30; the window's
crash has never been run.

## Decision

The owner's five choices of 2026-11-25, each the recommended option:

- Every path and every text given to the tool is written in the log through `LogText.Text`: as
  given, its backslashes and its letters included, save each control character, written `\xNN`
  (a line feed `\x0A`). R-041, R-042 and R-046 say so.
- A backslash in a card is written `\x5C`, so every `\xNN` of a card line stands for one byte.
- A read line writes a key's value where the reader takes it, after the card's first `=`; a card
  with no `=` keeps its text from column 9.
- The new file's dialog starts in the folder of the new file's path, made whole against the
  destination's folder as a run takes it, with its name typed; beside the destination when its
  box is empty (no name) or its folder does not exist (the name typed). Every dialog takes its
  box's whole path, so a quoted one proposes its folder (R-051).
- The crash paragraph says it is the console's and that the window's crash has not been run;
  nothing is measured for it.

## Alternatives rejected

- **The line breaks replaced in one place, the line's layout**: it would catch lines not yet
  written, but it changes the layout the siblings share in shape and the tests' capture, and
  reads worse than a `LogText` piece beside the card's.
- **A card's backslash left as itself, the ambiguity written down**: the escape costs one test of
  a character, and no log of the owner's changes by it.
- **Only `=` in column 9 taken without its space**: `NAXIS1    = 100` would still read
  `NAXIS1== 100`. **Left as it was**: the log would keep saying a value the reader does not read.
- **The new file's dialog at the box's folder without the name**, and **always beside the
  destination, the note corrected**: the name typed is the one the box already holds.
- **The window's crash measured**: a copy of the window made to fail, started from Git Bash and
  from PowerShell, could put Windows's error dialog on the owner's screen, for a paragraph the
  list above it already marks as not run.

## Consequences

`R041_AnArgumentHoldingALineBreakStaysOnTheFirstLine`, `R042_APathHoldingALineBreakSplitsNoLine`,
`R042_AnOptionOrALangValueHoldingALineBreakSplitsNoLine`,
`R042_ABackslashInACardIsLoggedAsItsHexCode`, `R042_AReadLineWritesAKeysValueAsTheReaderTakesIt`
(its case with no `=` now `R042_AReadLineWritesACardWithNoEqualsSignAsItsTextFromColumn9`, green
before and after) and `R051_EachDialogStartsWhereItsBoxPoints` were red before the changes. The
window's lines go through `LogText.Text` too, so the rule has no exception, though a path there
cannot hold a CR or an LF, Windows allowing no character 1 to 31 in a file name; a refused `--lang`
in the window is written in `App`, which no test starts (ADR 0041). A path in a log line still shows
its backslashes as they are, so a folder named `x0A` reads like an escape there; a path is never
given back from the log.
