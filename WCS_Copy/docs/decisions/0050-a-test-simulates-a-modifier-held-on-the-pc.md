# 0050. A test simulates a modifier held on the PC

Date: 2026-11-26
Status: accepted 2026-11-26

## Context

Since ADR 0049 the window reads the modifier keys through `ReadModifiers`, and the tests'
`PressF1` sets it to the keys the test holds. The failure it fixed was shown with a real Shift
held through `keybd_event`, by a probe and over a run of the tests, neither of them a test in
the suite. The fix was then checked once by hand, with the default made to answer Shift for one
run; that showed only that no test reaches the default. No test showed that a key held on the PC
leaves a test's F1 acting as with no key held.

ImageVisualCompare measured on 2026-11-25 that `SetKeyboardState`, called on the tests' STA
thread, marks Shift down in that thread's own key state, with no input sent: `Keyboard.Modifiers`
there then read `Shift`, still did 1.3 s later, and read `None` once the saved state was put
back. It added two tests made that way (its ADR 0081). On 2026-11-26 the owner asked for the
same test here.

## Decision

1. **One test marks Shift held on the test thread.**
   `R039_AModifierHeldOnThePcLeavesF1AsWithNoKeyHeld` marks Shift down in the test thread's key
   state with `SetKeyboardState` and checks that F1, pressed through `PressF1`, still opens the
   manual as with no key held. The helper is ImageVisualCompare's.
2. **It is shown able to fail.** With `PressF1` setting `ReadModifiers` to the test's keys and
   the PC's keyboard together (`held | Keyboard.Modifiers`), which reads the keyboard as the
   window did before ADR 0049, the test failed with `Assert.True() Failure` on the press. The
   other 20 tests of `HelpTests` and `WindowLoggingTests` passed in that run.

The owner asked for this on 2026-11-26, as proposed.

## Alternatives rejected

- **A real key held through `keybd_event` or `SendInput`, as ADR 0049's probe did.** The key
  reaches the program in front, so such a test could run only when nobody uses the PC, never in
  a gate.
- **Left as it was.** That a press through `PressF1` never reads the PC's keyboard rested on the
  helper's code alone; the run checked by hand could not have caught `PressF1` reading the
  keyboard itself.

## Consequences

The requirements do not change: R-039 has one test more. That test reads `Keyboard.Modifiers`
itself, on purpose, to check that the mark took, so it is the one window test whose outcome can
still depend on the PC's keyboard: a modifier that goes down or up on the PC in the instant
between the mark and the read can fail it. That the mark clears a modifier really held on the PC
was not measured with a real key, here or in ImageVisualCompare.
