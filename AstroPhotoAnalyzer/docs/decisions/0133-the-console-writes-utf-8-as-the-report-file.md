# 0133. The console writes UTF-8, as the report file

Date: 2026-11-26
Status: accepted 2026-11-26

## Context

The console wrote stdout and stderr in the code page of the console it was started from, and
the `-o` file in UTF-8 (`ReportWriter.SaveFull`), so the same report had two encodings (CR-036
of the code review of 2026-11-13). The tool's own texts are ASCII in both languages; what is
not is what the user brings: the image's path, the name inside an ICC profile, a note the
reader quotes from a file. Measured on 2026-11-26 with the built console on a copy of
`Orion_with_WCS.fit` named `poză_é_ș.fit`:

| Where | The name's bytes | Read as |
| --- | --- | --- |
| `cmd`, code page 850, `> r.txt` | `70 6F 7A 61 5F 82 5F 3F` | `poza_é_?`: `ă` flattened, `ș` lost |
| `cmd`, code page 852, `> r.txt` | `70 6F 7A C7 5F 82 5F 3F` | `poză_é_?`: `ș` lost |
| `-o o.txt`, either page | `70 6F 7A C4 83 5F C3 A9 5F C8 99` | UTF-8, no byte order mark, every letter |

A probe program tried the ways to make them one:

- the console's page switched to UTF-8 for the run, or UTF-8 written only when the output is
  redirected: both gave the `-o` bytes in `cmd`;
- in Windows PowerShell 5.1 with its console at 850 both gave `poz─â_├®_╚Ö` through `>` and through
  a pipe, where the console's page gave `poza_é_?`: PowerShell decodes a program's output itself,
  with the page it read when it started, and nothing the program does changes that;
- started with no console at all (`DETACHED_PROCESS`, its output in a file) the probe wrote
  `70 6F 7A 61 5F E9 5F 3F`, the system's ANSI page, with the switch as without it: there is
  no console to switch, the attempt throws, and .NET falls back to that page, not to UTF-8.

LightsCheck's console switches the console to UTF-8 for the run and puts it back (its R-040,
for the SynScan arrows). On 2026-11-26 the owner chose UTF-8 here too, knowing the PowerShell
case, over leaving the two encodings and writing the limit down.

## Decision

`Program.Main` does two things before the run, since neither is enough alone:

- it switches the console's output code page to UTF-8 and puts the previous one back after the
  run (`Program.SwitchToUtf8`, LightsCheck's): a console window then reads the bytes as what
  they are, and it is left as it was, since the page belongs to the window and outlives the
  process. With no console to switch, nothing is switched and nothing is put back;
- it writes stdout and stderr through UTF-8 writers of its own, without a byte order mark
  (`Program.Utf8`), instead of `Console.Out` and `Console.Error`: the bytes are UTF-8 on a
  screen, in a file, in a pipe and with no console at all, where the switch alone left the
  system's page.

`AnalyzerCli.Run` is not touched: it writes text to the writers it is given, and the tests and
the golden files compare that text.

## Alternatives

- **Leave the console's page, document `-o`.** No code, but a report redirected in `cmd`, the
  shell the README's examples are written for, keeps losing letters, and on the screen a letter
  the page lacks is a `?`.
- **The switch alone, as LightsCheck's.** Measured: a console started by a program that has no
  console writes the system's page, so the file a launcher or a scheduled task collects would
  still differ from the `-o` file.
- **UTF-8 only when the output is redirected.** The same files, and the screen left as it was:
  two behaviours to explain for no gain, since the screen is where a lost letter is seen first.
- **A UTF-8 byte order mark on the output.** It would let Windows PowerShell 5.1 guess the
  encoding of a file written by `cmd`, but it does nothing for PowerShell's own `>`, and the
  `-o` file has none.

## Consequences

- Measured after, the same file and pages: the redirected report holds
  `70 6F 7A C4 83 5F C3 A9 5F C8 99`, as the `-o` file; the two files are the same but for one
  empty line the redirected one ends with, as before the change (12517 and 12515 bytes); the
  console was at 850 again after the run. With no console at all the refusal reads `ERROR: the
  file does not exist: poză_é_ș.fit` in UTF-8.
- In Windows PowerShell 5.1 a report sent through `>` or a pipe shows a letter outside ASCII as
  two or three wrong characters (`poz─â_├®_╚Ö.fit`, measured after the change too), where it showed
  the letter or a `?` before. The README says to use `-o` there, and `known-limitations.md`
  holds the case.
- LightsCheck's console has the switch alone, and its comment says a run without a console
  writes UTF-8 either way; the probe says otherwise. That is LightsCheck's to look at.
- Guards: `ProgramTests.R191_TheConsoleIsSwitchedToUtf8ForTheRunAndPutBack` (the two delegates,
  with and without a console), `R191_TheWritersWriteUtf8WithoutAByteOrderMark` and
  `R191_AFileNameOutsideAsciiComesOutAsUtf8` (the built console started with its outputs in
  pipes, which was red at code page 850 before the change). The run with no console at all is
  measured by hand, not by a test.
