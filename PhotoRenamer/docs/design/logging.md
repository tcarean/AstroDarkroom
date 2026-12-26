# The diagnostic log

**Covers:** `src/PhotoRenamer.Core/Logging/`, `src/PhotoRenamer.Wpf/Loggers.cs`,
`tests/PhotoRenamer.Tests/LogCapture.cs`, `tests/PhotoRenamer.Tests/LogFiles.cs`,
`tests/PhotoRenamer.Tests/LoggingTests.cs`.

The behaviour is R-015 and R-016; the reasons are ADR 0003, which takes FlatCheck's log and its
measurements. `LogSetup` and `LogText` are copies of the CopyWcs project's, itself after FlatCheck's,
with their names kept.

## How the parts fit

`App`'s constructor calls `LogSetup.Apply` first, and `App.OnExit` calls `LogSetup.Close` last; both are
guarded, because the log never stops the program. `Apply`:

1. `Plan` reads the level from `PHOTORENAMER_LOG` and finds the folder. `ResolveFolder` tries `log`
   beside the program with a probe file, and opens the newest log for append, since a read-only one
   would pass the folder's probe and lose every line; when either fails it takes
   `%LOCALAPPDATA%\PhotoRenamer\log`.
2. `Build` makes one `AtomicFileTarget` and one rule from the level up. Above `Info` a second rule lets
   the process's own first and last lines through, so a log at `warn` still says which version wrote it
   and how it ended.
3. The hooks for exceptions nobody handled; the window adds its dispatcher's. `LogSetup.Fatal` writes one
   exception once, however many hooks see it.
4. The first line.

The configuration is set before any logger exists: a logger made first would let NLog load an
`NLog.config` it finds beside the program. That is why `App` and `LogSetup` fetch theirs on use.

## The lines

| Logger | Lines |
| --- | --- |
| `Process` | the first line, the last one, a crash |
| `App` | the language and the folder of the command line; a `--lang` not understood |
| `Window` | a folder picked, About, a close held during a rename |
| `PhotoFolder` | the folder with its counts, each date that is not certain with the reason, the time; what ended the reading; the `.xmp` files written or deleted since |
| `Renamer` | the prefix with the counts of each status, a line per name changed or put back, each failure with its exception, the outcome |

A name changed or put back is an `Info` line, written as it happens, so the log holds the way back even
after a crash. The words are English and never pass through `T(...)` or `Texts`
(`R016_NoLogLineGoesThroughTheTranslation`); a path or a typed text goes through `LogText.Text`, which
writes a control character as its code, so that a line stays one line.

## In the tests

`LogCapture` configures NLog once for each test assembly, at `Trace`, so every test also runs the log
lines on its path; a test that reads them opens a capture, which sees only its own call tree. Its `At`
runs an action at a given line, inside NLog's lock: it must not wait for another thread that logs.
`NLog.Targets.AtomicFile` ships one build for `net10.0` and one for `net10.0-windows`; each test project
loads its own, so the test of two writers is in both.
