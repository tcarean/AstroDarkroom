# 0049. The window reads the modifier keys through a seam

Date: 2026-11-25
Status: accepted 2026-11-25

## Context

`R035_AboutOpensFromItsButtonOnly` failed once in a gate on 2026-11-25, in a commit that did not
touch the window, and passed in the 13 runs that followed. The gate prints only `[FAIL]`, so the
failure's message was not kept.

The window takes F1 as Help's only when no modifier is held (R-039, ADR 0016). Its key handler
read the modifiers from `Keyboard.Modifiers`. That property asks Windows (`GetKeyState`) for the
state of the real keyboard. Measured on 2026-11-25, with the PC idle and Explorer in front:

- A probe built the tests' setup: an STA thread running a dispatcher, a window that is never
  shown, and the tests' key event. While one Left Shift was held through `keybd_event`, it read
  `Keyboard.Modifiers` as `Shift`, and its F1 was not taken. After the release it read `None`,
  and the F1 was taken.
- With Shift held for 4.8 s over `HelpTests` and `WindowLoggingTests`, 5 of the 16 tests failed:
  R035, three R039 tests and `R043_HelpWritesTheAddressItOpens`. Each failed with
  `Assert.True() Failure` on a press of F1. With no key held, all 16 passed.

So every window test that pressed F1 failed whenever someone, or another program, held Shift,
Ctrl, Alt or Windows on the PC while it ran. In R035, the press of F1 is the only step that reads
anything outside the test process. The window's behaviour was right; its tests depended on the
PC.

The window already has three seams that a test replaces: `OpenAddress`, `OpenAbout` and
`ShowFileDialog` (ADR 0041).

## Decision

1. **A seam for the modifiers.** `MainWindow.ReadModifiers`, a `Func<ModifierKeys>`, gives the
   modifier keys held. It is set to `() => Keyboard.Modifiers`, and the key handler hands what
   it returns to `IsHelpKey`. A person's F1 is read as before.
2. **The tests hold their own keys.** The tests' `PressF1` sets the window's `ReadModifiers` to
   the keys the test holds, none unless it names some, before it raises the key. A test that
   presses F1 through `PressF1` therefore never reads the PC's keyboard. Nothing stops a test
   that raises a key event of its own, or a new handler that reads `Keyboard.Modifiers`.
3. **F1 with a modifier is tested through the handler.**
   `R039_F1WithAModifierHeldIsNotTheHelpKey` holds Shift, Ctrl, Alt and Windows in turn. Until
   now only `IsHelpKey` was tested on its own.

The owner chose this on 2026-11-25, the recommended option.

## Alternatives rejected

- **The modifiers read from the key event's own keyboard, with a fake keyboard in the tests.**
  The window's code would hold no seam. But a `KeyboardDevice` made by a test hooks itself into
  the input handling of the thread's `InputManager` when it is made, beside the real keyboard.
  That would put WPF's internals into the shared test thread, for the rest of the run.
- **Left as it was.** The failure is rare, but a gate can run while the owner types elsewhere or
  while another session sends keys.
- **Each test waits until no modifier is held before it presses F1.** No change to the window,
  but a key can still go down between the check and the press. Considered while this was
  written, not put to the owner.

## Consequences

The requirements do not change: R-039 stays as written. The default of `ReadModifiers`, the
keyboard, runs in no test, as `OpenAddress`'s browser and `OpenAbout`'s modal window run in none.
ImageVisualCompare reads `Keyboard.Modifiers` in its main window, for F1, H, F, M and Ctrl+O, and
in its `CompareView`, for Ctrl+0 and Ctrl+1, and for Shift with Left and Right and with the wheel.
Its tests that press F1 and M through the main window's handler depend on the PC's keyboard in
the same way; that is a task of its own.
