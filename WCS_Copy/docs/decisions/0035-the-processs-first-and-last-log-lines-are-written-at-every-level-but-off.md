# 0035. The process's first and last log lines are written at every level but off

Date: 2026-11-23
Status: accepted 2026-11-23

## Context

Each process's log begins with a line that names the executable, its version, the arguments,
the folders and the machine, and ends with `exit <code> after <s> s` (R-041). Both are Info
lines, and `LogSetup.Build` had one rule from the chosen level up, so at `COPYWCS_LOG=warn`,
`error` or `fatal` neither was written: CR-024 of the review of 2026-11-16 read that a refused
copy at `warn` left a lone `WARN` line, with no version, no arguments and no exit, though R-041
says every process begins and ends with them. `RunClock`'s `copy ended without an outcome`, the
last line of a run that threw, was an Info line too, so it went the same way. A test of
2026-11-23 through the applications' configuration showed it: at `warn`, `error` and `fatal`
the file held the Warn or higher lines alone.

## Decision

The first and last lines are written at every level but `off`: above Info, `Build` adds a
second rule, Info alone on the `Process` logger (`LogSetup.ProcessLogger`), which writes only
those two lines; every other line follows the level, the process's own Error line for a task
nobody awaited included. `copy ended without an outcome` is written at Warn, since the run broke
off. The owner chose this on 2026-11-23, the recommended option.

## Alternatives rejected

- **Say in R-041 and the README that the two lines are Info lines.** A log asked to be short is
  still read to find which version wrote it and whether the process ended; without the two lines
  it cannot say either.
- **Write the two lines at Warn or Error.** They would read as a problem in every log, and a
  filter on the level would count them as one.

## Consequences

A log at `warn` reads as one of `debug` does, shorter: the first line, the warnings and errors,
the exit line. At Info and below nothing changes: the one rule takes the two lines and no second
rule is added (NLog 6.2.2 writes an event once into a target even when two rules send it there,
measured on 2026-11-23, so the second rule there would add nothing). The `ended without an outcome` line now shows as `WARN` at every level.
Guarded by `LoggingTests.R041_AboveInfoTheFirstAndLastLinesAreStillWritten`,
`R041_AtInfoAndBelowEveryLineOfTheLevelIsWrittenOnce`, `R041_TheConfigurationHasOneFileTargetAndNoConsole`
(one rule at Debug) and
`R042_ARunThatEndsWithoutAnOutcomeIsAWarning`.
