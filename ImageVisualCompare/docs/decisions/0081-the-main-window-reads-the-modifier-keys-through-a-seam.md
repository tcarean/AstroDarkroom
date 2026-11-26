# 0081. The main window reads the modifier keys through a seam

Date: 2026-11-25
Status: accepted 2026-11-25

## Context

CopyWcs's window test R035 failed once in a gate on 2026-11-25; the gate kept no message. The
cause, shown that day in CopyWcs by reproducing the failure (its ADR 0049): its F1 handler read
`Keyboard.Modifiers`, which asks Windows (`GetKeyState`) for the calling thread's key state, and
that state follows the PC's real keyboard even on the tests' STA thread, whose windows are never
shown. With one Left Shift held, the 5 tests that press F1 failed; the 16 tests of their two
classes ran. CopyWcs's F1 test was copied from this project's.

ImageVisualCompare's main window reads `Keyboard.Modifiers` in `OnPreviewKeyDown` for Ctrl+O, H,
F, M and F1. Five tests press F1 or M through that handler:
`R066_F1AndHelp_OpenTheManualAtTheSectionOfTheViewOnScreen`,
`R066_F1UnderTheLoadingVeil_OpensOpeningAPair`, `R066_AHeldF1_OpensTheManualOnce`,
`R067_M_HidesTheMinimapAndTheZoomBadge_AndShowsThemAgain` and `R067_AHeldM_ActsOnce`. Each
would fail whenever Shift, Ctrl, Alt or Windows was held on the PC while it ran: the two tests
below show it for Shift, and the handler takes F1 and M only when no modifier is held.

Measured on 2026-11-25, without sending a key: `SetKeyboardState`, called on an STA thread that
runs a dispatcher with a window never shown, marks Shift down in that thread's own key state.
`Keyboard.Modifiers` there then read `Shift`, and still did 1.3 s later; it read `None` once the
saved state was put back. Two tests made that way, Shift marked held and then F1 or M pressed,
failed on the code before this decision with `Assert.True() Failure` on the press.

`CompareView` reads `Keyboard.Modifiers` too: in `OnKeyDown`, for Ctrl+0 and Ctrl+1 and for
Shift with Left and Right, and in its wheel handler, for Shift. No test's result depends on
those reads. The one test whose key reaches `OnKeyDown`, `R063_UpAndDown_...`, presses Up, Down
and Tab, whose outcome no modifier changes.

## Decision

1. **A seam on the main window.** `MainWindow.ReadModifiers`, a `Func<ModifierKeys>`, is set to
   `() => Keyboard.Modifiers`. `OnPreviewKeyDown` reads it once, at its top, and uses what it
   gives in its four branches. A person's keys are read as before.
2. **The tests hold their own keys.** The tests' `Press` and `PressF1` take the window and the
   keys held, none by default. They set the window's `ReadModifiers` to those keys before they
   raise the key. A test that presses through them never reads the PC's keyboard. Nothing stops
   a test that raises a key event of its own, or a new handler that reads `Keyboard.Modifiers`.
3. **F1 and M with a modifier are tested through the handler.**
   `R066_F1WithAModifierHeld_OpensNothing` and `R067_MWithAModifierHeld_HidesNothing` hold Shift,
   Ctrl, Alt and Windows in turn.
4. **A key held on the PC is simulated.** `R066_AModifierHeldOnThePc_LeavesF1AsWithNoKeyHeld`
   and `R067_AModifierHeldOnThePc_LeavesMAsWithNoKeyHeld` mark Shift down, and every other
   modifier up, in the test thread's key state with `SetKeyboardState`, check that
   `Keyboard.Modifiers` reads Shift, and press F1 and M, which must act as with no key held. They
   are the failing tests this change started from. Their check reads the keyboard on purpose: a
   real modifier going down or up in the instant between the mark and the read still reaches it.
5. **`CompareView` keeps reading the keyboard.** A future test that presses its keys, or turns
   the wheel with Shift, through its handlers needs the same seam there.

Points 1 with 5, and 4, are the owner's two answers of 2026-11-25, the recommended options.
Points 2 and 3 follow CopyWcs's ADR 0049, and the owner approved them with the plan
(`docs/plans/2026-11-25-make-the-key-tests-independent-of-the-keyboard.md`).

## Alternatives rejected

- **The seam on `CompareView` too.** No test would use it today, so it would be code that no
  test runs.
- **The modifiers read from the key event's own keyboard, with a fake keyboard in the tests.**
  The window's code would hold no seam. But a `KeyboardDevice` made by a test hooks itself into
  the input handling of the thread's `InputManager` when it is made, beside the real keyboard.
  That would put WPF's internals into the shared test thread, for the rest of the run.
- **The helpers clearing the thread's key state with `SetKeyboardState`, and no seam.** No change
  to the window. But a change of the real keyboard reaches the thread's key state, as CopyWcs's
  probe saw with a Shift held, so a key going down between the clearing and the press would
  still be read.
- **Left as it was.** The failure is rare, but a gate can run while the owner types elsewhere or
  while another session sends keys.

## Consequences

The requirements do not change: R-063, R-066 and R-067 already say "without a modifier" or
"with Ctrl alone". The default of `ReadModifiers`, the keyboard, runs in no test, as
`OpenAddress`'s browser runs in none. `CompareView`'s reads of the keyboard stay, as point 5
says. ADR 0075 and ADR 0078 give as the reason for their guards that a test cannot hold a
modifier down; since this decision a test can, through `ReadModifiers` for the main window and
`SetKeyboardState` for any handler, and the guards stay as they are. Each of the two carries a
dated note saying so.

Source: src/ImageVisualCompare.Wpf/MainWindow.xaml.cs;
tests/ImageVisualCompare.Tests/MainWindowTests.cs; CopyWcs's ADR 0049.
