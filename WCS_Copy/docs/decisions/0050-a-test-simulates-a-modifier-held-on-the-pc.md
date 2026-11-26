# 0050. A test simulates a modifier held on the PC

Date: 2026-11-26
Status: accepted 2026-11-26

## Context

Since ADR 0049 the window reads the modifier keys through `ReadModifiers`, and the tests'
`PressF1` sets it to the keys the test holds. The failure it fixed was shown by a probe outside
the tests, with a real Shift held through `keybd_event`, and the fix was checked once by hand,
with the default made to answer Shift for one run. No test showed that a key held on the PC
leaves a test's F1 as it is.

ImageVisualCompare measured on 2026-11-25 that `SetKeyboardState`, called on the tests' STA
thread, marks Shift down in that thread's own key state, with no input sent: `Keyboard.Modifiers`
there then read `Shift` until the saved state was put back. It added two tests made that way
(its ADR 0081). On 2026-11-26 the owner asked for the same test here.

## Decision

1. **One test marks Shift held on the test thread.**
   `R039_AModifierHeldOnThePcLeavesF1AsWithNoKeyHeld` marks Shift down, and every other
   modifier up, in the test thread's key state with `SetKeyboardState`. It checks that
   `Keyboard.Modifiers` reads Shift, presses F1 through `PressF1` and checks that the manual
   opens at the window's section, as with no key held. The saved state is put back when the
   press is done. The helper is ImageVisualCompare's.
2. **It is shown able to fail.** With `PressF1` setting `ReadModifiers` to the test's keys and
   the PC's keyboard together (`held | Keyboard.Modifiers`), which reads the keyboard as the
   window did before ADR 0049, the test failed with `Assert.True() Failure` on the press. The
   other 20 tests of `HelpTests` and `WindowLoggingTests` passed in that run.

The owner chose this on 2026-11-26 ("Da, adaugă-l").

## Alternatives rejected

- **A real key held through `keybd_event` or `SendInput`, as ADR 0049's probe did.** The key
  reaches the program in front, so such a test could run only when nobody uses the PC, never in
  a gate.
- **Left as it was.** That a press through `PressF1` never reads the PC's keyboard rested on the
  helper's code and on one run checked by hand, which no test repeats.

## Consequences

The requirements do not change: R-039 has one test more. The test reads `Keyboard.Modifiers` on
purpose, to check that the mark took, so a real modifier going down or up in the instant between
the mark and the read still reaches it. That the mark clears a modifier really held on the PC
was not measured with a real key, here or in ImageVisualCompare.

Source: tests/CopyWcs.Wpf.Tests/HelpTests.cs; ImageVisualCompare's ADR 0081.
