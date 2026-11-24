# 0040. What only a process of its own shows is tested on the console built beside the tests

Date: 2026-11-23
Status: accepted 2026-11-23

## Context

The tests drive the console in process, through `CopyWcsCli.Run(args, stdout, stderr)`: `Main`
is a shim (ADR 0009), and new console behaviour goes where such a test reaches it. Two things are
out of that reach, and the review of 2026-11-16 listed both as weak tests:

- **The language with no `--lang`** (R-021; CR-029). `Ui.Default` starts as `StartupDefault`,
  English, but the test assembly sets it to Romanian before any test (`RomanianByDefault`), so
  the tests written before the English interface keep their Romanian wordings; the one test of
  R-021 with no `--lang` runs inside an English scope. No test could see a wrong initial value.
- **The log's first and last lines** (R-041; CR-031). Only `Program.Main` and `App` call
  `LogSetup.Apply` and `Close`, and `OnlyTheTwoEntryPointsConfigureTheLog` keeps it so: in the
  test process, every test writes into the capture `LogCapture` installs before any test runs.
  The text of the first line is tested (`StartupLine`), the level rules through a factory of their
  own; that `Main` writes both lines, `Close` with the time since `Apply`, was seen only in runs by
  hand.

`copywcs.exe` is built beside the tests, the test project referencing the console's. LightsCheck
runs its built console the same way, for the same two reasons (its R-060 test and its log tests).

## Decision

A test that needs a process of its own runs `copywcs.exe` from the tests' folder as a child
process: in a temporary working folder of its own, without a window, its output read while the
test waits at most 30 s for its end (past that it is killed and the test fails), its level
variable `COPYWCS_LOG` set by the test (`off` when the log is not what it looks at). Its log
goes where the console's always goes, `log\copywcs*.log` beside the
executable; the test finds its lines by the process id, from the first line, which names its
working folder, on, the files opened sharing every access. Two tests do so:
`LanguageTests.R021_WithoutLangTheRealConsoleSpeaksEnglish` (`--help`, no `--lang`: the English
usage) and `LoggingTests.R041_TheRealConsoleBeginsAndEndsItsLogWithItsFirstAndLastLines`. Every
other console test stays in process.

## Alternatives rejected

- **The core loaded a second time, in an `AssemblyLoadContext` of its own, to read
  `Ui.Default`.** It shows the initialiser and nothing of `Main`'s path, and nothing of the log.
- **`LogSetup.Apply` and `Close` called in the test process.** They would set NLog's
  configuration for every test running beside them, out of the capture, and `Close` shuts NLog
  down.
- **Leave both to runs by hand.** They were seen once, on 2026-10-30; nothing would see them break.

## Consequences

The two tests depend on the executable beside them and say so when it is missing; each takes a
few tenths of a second. The log test leaves its lines in the tests' `bin\...\log` folder, which
git does not track, as a run of the built console does.
