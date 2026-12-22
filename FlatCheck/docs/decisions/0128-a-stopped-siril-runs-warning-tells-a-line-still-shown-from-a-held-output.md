# 0128. A stopped Siril run's warning tells a line still shown from a held output

Date: 2026-12-22
Status: accepted 2026-12-22
Supersedes: 0111 in part (the Warn line's cause)

## Context

ADR 0111 reports a stopped run as stopped 2 s after the kill when its output is still open, with
a Warn line saying a process `siril-cli` started still holds the output. The review of the R-142
branch on 2026-12-22 read that the output is also still open when no process survives and the
window is more than 2 s behind: the output's end is signalled only once the last line read has
been handed to the window, and at the end of a long log the window shows each line more slowly
than Siril printed it (ADR 0127 measured the last line 9.7 s after the exit with 3000 lines in
the log). The Warn line then blamed a process that did not exist.

ADR 0127 fixed the same false cause for a run that exits by itself by reading the silence: 2 s
without a line mean that a process holds the output. After a stop the silence cannot tell. The
2 s are counted from the kill, not from the last line, so a line taken after the kill (the last
ones Siril printed, still in the pipe, or still waiting for a window that is behind) leaves less
than 2 s of silence when the wait ends, even when a surviving process that prints nothing holds
the output.

## Decision

The assistant's choice, made without asking first, which the owner accepted on 2026-12-22 after
the review of the branch, together with the review's three fixes.

When a stopped run is reported as stopped with its output still open, the Warn line reads
whether a line is being handed to the window at that moment (`SirilScriptRun.LineClock.InHand`).
If one is, the line says that lines were still coming, that a process `siril-cli` started may
still hold the output, and that those not shown yet are left out: a line in hand does not rule
out a process the kill could not find, such as one started through a launcher that has already
exited. If none is, the readers are waiting on the pipe, which a process still holds, and the
line says, as before, that a process `siril-cli` started is still running. The same reading
serves the stop after which `siril-cli` itself outlived the kill. The bound of ADR 0111, 2 s,
does not change.

## Alternatives rejected

- **The silence, as after an exit of its own (ADR 0127).** Wrong when Siril's last lines are
  taken after the kill and a process that prints nothing holds the output: less than 2 s of
  silence then reads as lines still coming.
- **No line taken since the kill means a process holds the output.** Wrong in the same case.
- **Wait while lines still come, as after an exit of its own.** That changes the stop itself,
  which ADR 0127 kept at 2 s since the user asked for the end; only the log line was wrong.

## Consequences

- The reading is of one moment. Between two lines the readers hold none for a moment only, so a
  window that is behind may still, rarely, be read as a process that holds the output.
- R-140 holds the behaviour. `R140_AStopWhileALineIsStillShownSaysThatLinesWereStillComing` in
  `SirilRunTests.cs` stops a run while a line takes longer than the grace to show, with nothing
  left running, and checks both parts of the line;
  `R140_AStopEndsTheRunEvenWhenAChildOfSirilCannotBeKilled` also checks, when its child survived
  the stop, that the line names a process. The new test adds about 2 s to the gate.
