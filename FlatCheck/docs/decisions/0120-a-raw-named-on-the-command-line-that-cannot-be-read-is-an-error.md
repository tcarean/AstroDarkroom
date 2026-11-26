# 0120. A --raw file that cannot be read is the run's error, not a gap of the comparison

Date: 2026-11-26
Status: accepted 2026-11-26

## Context

`StructureRun.Compare` turns every failure to read the raw into `StructureOutcome.RawError` and
goes on: the report says `cannot compare: the raw beside the master could not be read (...)`
and the verdict is the five tests'. That is right for the window, which picks the first raw of
`flats/` itself: a broken file there should not cost the user the five tests.

The console's `--raw` is another case: the user named the file. R-002 says a missing file is
exit 1. Measured on 2026-11-26 on a real master, with a typo in the extension
(`--raw flats/DSC_0136.NFE`): the whole report after the seconds the master takes, the sentence
above in the middle of it, `VERDICT: ACCEPTABLE` and exit 2, the master's own verdict; on a
good master the exit code is 0. A script that checks the exit code sees a clean run that never
compared anything. The review of 2026-11-13 (CR-028) left to the owner whether this is a defect.

## Decision

The owner's choice of 2026-11-26: a `--raw` file that is missing or cannot be read is an error,
exit 1, whatever the reason (no such file, not a raw, a damaged file), before the master is
read. `StructureQuery.RawRequired`, false by default, says the raw was named by the user; the
console sets it whenever `--raw` is given. With it, `StructureRun.Analyze` reads the raw's
metadata first and a failure throws an `IOException` whose message names the file and carries
the reader's own message, `the raw given with --raw could not be read: <file>: <message>`; the
console prints it as every other error. The window and `SplitRun` leave it false and behave as
before.

## Alternatives rejected

- **An error only when the file does not exist.** A file that is there but cannot be read (a
  `.NEF` cut mid-copy, a text file) would still end in a report and the master's exit code: the
  same silent "nothing was compared", for the same slip of naming the wrong file.
- **Leave it: the report says so.** The exit code is what a script reads, and R-002 promises it
  is non-zero whenever the run is not clean.
- **A check in the console (`File.Exists`) before the run.** It would cover only the missing
  file, and the decision that a raw is an input would sit outside the core, where the window
  could not share it later.

## Consequences

- A raw that is read but says nothing about the lens stays a gap (R-106), and so does a raw the
  window found: only the read itself is the error, and only for a named raw.
- "Cannot be read" includes a machine on which LibRaw does not load (R-124): there
  `flatcheck master.fit --raw flats/DSC_0001.NEF` used to print the five tests with the gap and
  now stops with the error, whose text still carries LibRaw's sentence "the FITS modes work
  without it". The plain run on the master, without `--raw`, works there as before.
- `--raw` beside a mode that does not read it (`--synthetic`, `--against`, `--lenses`, `--expo`,
  `--histeq`, `--light`: only the structure mode reads it) is ignored as before.
