# 0072. Stop ends the measuring too, and the window says it is stopping

Date: 2026-11-22
Status: accepted 2026-11-22

## Context

`DarkSeriesRun.Run` takes a cancellation token and promised that it "stops the decoding and the
measuring". The code review of 2026-11-13 (CR-022, `confirmed`) read that only the decoding of
the frames (`FrameStack.Load`) and the lights' loop (`LightsAnalyzer.Analyze`) looked at it: the
headers read for the inventory, the biases' figures, the masters and every dark's figures, and
the partner's master did not, and `Run` never looked between its steps. In the window, Stop only
cancelled the token; the progress reports of a cancelled run are dropped, so the wait line and
the bar stood still, with both Stop buttons live, until the run came back.

Measured on 2026-11-22 on `main`'s code, on two real sets with their files in the system's
cache, a stop asked at the first report of a phase (a throw-away test, kept outside the
repository):

| Set | Stop asked at | The run then |
|---|---|---|
| Library idx67 (30 darks) | before the run starts | throws after 0.5 s (the 30 headers are read first) |
| Library idx67 | `Reading the darks 1 / 30` | throws at once |
| Library idx67 | `Measuring the darks 1 / 30` | goes on for 11.5 s, to `30 / 30`, and returns a whole result |
| Smida (20 darks, 30 biases, 32 lights) | before the run starts | throws after 1.2 s (82 headers) |
| Smida | `Measuring the darks 1 / 20` | goes on for 7.1 s, to `20 / 20`, then throws at the lights |

The window threw the result away on its own token, so nothing wrong was shown: seconds of a
screen that looks stuck, and a full stack of frames held for them.

The entry also says that a partner or lights chosen during the measuring start a second run
while the first still holds its stack. That cannot be done with the mouse: while a run is in
flight, a stopped one included, `Choose folder...` is disabled and the wait screen covers the
tabs' buttons. It is not a reason of this decision.

LightsCheck had the window's half of this (its CR-022) and settled it on 2026-11-21 (its R-097).

## Decision

1. **The core.** Every step that takes time looks at the token (R-128): the inventory before
   each file's header, the biases' and the darks' measuring before each frame, plane and row
   (the token goes into their `ParallelOptions`) and between their single-threaded steps, the
   partner's master before each row; `DarkSeriesRun.Run` looks between its own steps. A run
   asked to stop throws `OperationCanceledException` and never returns a result. No figure
   changes: nothing is computed differently.
2. **The window**, as LightsCheck's: the Stop buttons call `MainViewModel.Stop()`, which sets
   the wait line to `Stopping... The frames being worked on now are finished first.` (`Se
   opreste... Cadrele la care se lucreaza acum se termina intai.`), takes `CanStop` false, which
   both buttons bind as `IsEnabled`, and cancels. The line stays until the run has returned;
   then `The analysis was stopped.` as before.

The line says `worked on`, where LightsCheck's says `read`: here a frame may be read or
measured at that moment. The owner approved the two wordings with the plan of 2026-11-22.

## Alternatives rejected

- **The window alone** (say "stopping" and wait). The seconds would still be spent, on work
  whose result is thrown away, with the stack held.
- **A token inside each frame's figures.** A frame in work finishes, a second or so at 24 Mpx;
  cutting into it would thread the token through every estimator for no gain a person sees.

## Consequences

- The console passes no token, as before; what Ctrl+C leaves behind is CR-059.
- The steps on one thread inside the darks' measuring (the noise curve, the hot pixels'
  stability) are not cut short once started; the stop is looked at before each.
- The timings after the fix are in the plan `docs/plans/2026-11-22-fix-cr-021-to-cr-025.md`.
