# 0127. A Siril run ends two silent seconds after Siril has exited by itself

Date: 2026-12-21
Status: accepted 2026-12-21
Supersedes: 0111 in part (the bound for a stopped run alone)

## Context

ADR 0111 bounded the wait for `siril-cli`'s output after a stop only, and left a run nobody stops
waiting for it without a limit, since no real Siril run had been seen to leave a process that
holds the output. On 2026-12-21 one did: a test on the real Siril 1.4.4 waited 68 minutes after
`siril-cli` had exited, until its child `gspawn-win64-helper-console.exe`, suspended with 0 s of
CPU, was ended by hand. In the window such a run stays "running" until the user presses stop.

Measured the same day on .NET 8, the real `siril-cli` started one run at a time with `-i` and an
empty private copy, on scripts of two or three commands that end well or fail (0.4 s a run):

- The helper is the one Siril starts at every start to ask its Python for its version. It was
  alive at the exit in all 38 runs.
- In 35 of them the output closed 157 to 270 ms after the exit (median 191 ms). In 3 the helper
  stayed suspended and the output was still open after 12 s; ending the helper closed it at once.
- The last line always came before the exit, by 41 ms or more.

How long the window needs for the last lines was measured on the real run window, off screen, fed
100 lines at once by a fake `siril-cli` that exits and leaves a child holding the output. Each line
costs more the longer the log already is, so up to 61 lines were still to be shown at the exit:

| lines already in the log | last line shown after the exit | longest silence after the exit |
|---|---|---|
| 0 | 635 ms | 65 ms |
| 300 | 1456 ms | 97 ms |
| 1000 | 3849 ms | 121 ms |
| 3000 | 9705 ms | 218 ms |

## Decision

The owner's choice of 2026-12-21, among the first three below. Once `siril-cli` has exited by
itself, the run ends with its exit code as soon as the output closes, and otherwise after
`SirilScriptRun.OutputGrace` (2 s) without a new line, or `SirilScriptRun.OutputLimit` (30 s)
after the exit whatever still comes. A line the window has not finished showing is not silence.
A run that ends with the output open leaves a Warn line in the log; the screen does not say it.
The line names the cause the wait can tell: 2 s without a line mean a process holds the output;
the limit means lines were still coming, from such a process or from a window slower than the
script, and the lines not shown yet are dropped.

A stopped run keeps ADR 0111's rule: 2 s after the kill, lines or not, since the user asked for
the end.

## Alternatives rejected

- **2 s from the exit, as after a stop.** The simplest, but it drops the last lines, the ones that
  say why a script failed, once the log has some hundreds of lines.
- **10 s from the exit.** Every such run stays "running" for 10 s, and at 3000 lines the margin is
  0.3 s.
- **No wait for the output after the exit.** What is still in the pipe is lost every time.
- **End the processes Siril left behind.** That closes the output, but such a process may be a
  program the script started on purpose, and FlatCheck cannot tell it from a stuck helper.

## Consequences

- An ordinary run is as fast as before: the wait ends when the output closes.
- The surviving process is left alone. A suspended helper stays until the user signs out, about
  1.6 MB each, and keeps open what it inherited: after such runs the script's file could not be
  deleted. A split's temporary folder may stay behind for the same reason.
- A stop pressed during the wait is reported as a stop, although the script had already ended.
- With the fix, 46 runs of the same scripts on the real Siril all ended with the right code and
  every line. In 11 the helper stayed suspended; the slowest of those took 2.8 s in all.
- R-142 holds the behaviour. Its tests in `SirilRunTests.cs` add about 15 s to the gate: a child
  that holds the output, lines shown more slowly than the grace, the silence that starts again
  with every line, the limit, and the log line when the limit ends the wait, each seen to fail on
  a version of the code without the part it guards; and a stop pressed during the wait, which was
  a stop before too. The test of the log line gives the run a limit of 1 s, through the test
  overload of `SirilScriptRun.For`.
