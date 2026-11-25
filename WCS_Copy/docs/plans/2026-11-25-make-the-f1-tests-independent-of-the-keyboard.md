# Make the window's F1 tests independent of the PC's keyboard

Date: 2026-11-25. The owner's answer of that day: option A ("Da, varianta A").

*Note (2026-11-25, as the plan was saved): the quoted answer is the owner's Romanian, "yes,
option A"; the plan should have given it in English, and the approved text keeps it.*

## Context

`R035_AboutOpensFromItsButtonOnly` failed once in a gate of the Cleanup 15-26 task. The gate prints
only `[FAIL]`, and the test passed in the 13 runs after that. The owner asked for the cause.

**Measured on 2026-11-25**, with the PC idle and Explorer in front:
- `MainWindow.OnPreviewKeyDown` (`src/CopyWcs.Wpf/MainWindow.xaml.cs:281`) calls
  `IsHelpKey(e.Key, Keyboard.Modifiers)`. `Keyboard.Modifiers` calls Win32 `GetKeyState`, which
  follows the real keyboard on the tests' STA thread, even though its windows are never shown.
- A probe in the scratchpad (`scratchpad\keyprobe`) builds the thread, the window and the key
  event as the tests do.
  - With one Left Shift held through `keybd_event`, it read `Keyboard.Modifiers=Shift`, and the
    test's F1 was not handled.
  - After the release, it read `None` and the F1 was handled.
- With Shift held 4.8 s over `HelpTests|WindowLoggingTests`, 5 of the 16 tests failed:
  - `R035_AboutOpensFromItsButtonOnly`, `R039_F1AndHelpOpenTheSectionOfTheCardOnScreen`,
    `R039_DuringARunHelpOpensTheWindowsSection`, `R039_AHeldF1OpensTheManualOnce` and
    `R043_HelpWritesTheAddressItOpens`.
  - Each failed with `Assert.True() Failure` on a `PressF1`.
  - With no key held, all 16 pass.
- R035's only step that reads anything outside the process is `PressF1`.

The window's behaviour is right: F1 with a modifier is not Help's (R-039). What is wrong is the
tests: they depend on what someone, or another session, holds on the keyboard during a gate.
`window.md` already notes that "a test's key event reads the real keyboard's state".

## The owner's choice: option A, a seam

The window reads the modifiers through a property that a test replaces. The same pattern is
already used for `OpenAddress`, `OpenAbout` and `ShowFileDialog` (ADR 0041).

The rejected options go into the ADR:
- **B:** read the modifiers from the event's own keyboard and give the tests a fake
  `KeyboardDevice`. A fake device's constructor hooks the thread's `InputManager` and claims
  raw keyboard input.
- **C:** leave it as it is.

## Changes, in one worktree

The worktree is `WCS_Copy/.claude/worktrees/Make-the-CopyWcs-F1-tests-independent-of-the-keyboard`.
- Its branch is `claude/Make-the-CopyWcs-F1-tests-independent-of-the-keyboard`, made from
  4d825805 and already built.
- The project is `<worktree>\WCS_Copy`.

**`src/CopyWcs.Wpf/MainWindow.xaml.cs`**
- Add `internal Func<ModifierKeys> ReadModifiers { get; set; } = () => Keyboard.Modifiers;`.
- Its summary: the modifier keys held now, the keyboard's by default, which a test replaces so
  that no test reads the PC's keyboard (ADR 0049).
- `OnPreviewKeyDown` calls `IsHelpKey(e.Key, ReadModifiers())`.
- `IsHelpKey`'s `<param name="modifiers">` names `ReadModifiers`.
- Nothing else changes.

**`tests/CopyWcs.Wpf.Tests/HelpTests.cs`**
- `PressF1` takes the window and the keys held:
  `PressF1(MainWindow window, UIElement? on = null, bool isRepeat = false, ModifierKeys held = ModifierKeys.None)`.
  - It sets `window.ReadModifiers = () => held`.
  - It then raises the key on `on ?? window`.
  - Every press is therefore independent of the keyboard by construction, and a future test
    cannot forget it.
- Callers updated:
  - `PressF1(inside)` becomes `PressF1(w, inside)`.
  - The others already pass the window.
  - `WindowLoggingTests.R043_HelpWritesTheAddressItOpens` calls `HelpTests.PressF1(w)` and needs
    no change.
- New test, `R039_F1WithAModifierHeldIsNotTheHelpKey`:
  - A theory over Shift, Control, Alt and Windows, run through the window's own key handler.
  - With the modifier held (through the seam), the F1 is not handled and nothing opens.
  - On the same window, with none held, it opens `#the-window` once.
  - Today only `IsHelpKey` is tested for this.
  - To show the test can fail: for one run, the handler is made to ignore the modifiers
    (`IsHelpKey(e.Key, ModifierKeys.None)`). The test must be red, then the change is put back
    with `cp` and `touch`.
- The class summary names the seam.

**`docs/design/window.md`**
- The shape section: the handler reads the modifiers through `ReadModifiers`.
- The tests paragraph: replace "that the key handler hands it the keyboard's modifiers is not,
  since a test's key event reads the real keyboard's state" with what is now true:
  - `PressF1` sets the keys held, none by default.
  - The new theory runs the handler with each modifier.
  - The default, the keyboard, runs in no test.
  - Until 2026-11-25 the tests read the PC's keyboard, and a modifier held anywhere failed five
    of them.
- The ADR list at the top gets "for the modifiers read through a seam ADR 0049".

**`docs/decisions/0049-the-window-reads-the-modifier-keys-through-a-seam.md`** (new, accepted
2026-11-25)
- Context: the measurement above.
- Decision: option A.
- The alternatives B and C, and why each was rejected.
- Consequences: no requirement changes, R-039 stays as written.

**`CHANGELOG.md`**
- One `Internal` line: the window's F1 tests no longer read the PC's keyboard, so a modifier
  held during a gate no longer fails them (ADR 0049).

**`docs/plans/2026-11-25-make-the-f1-tests-independent-of-the-keyboard.md`**
- This plan, with an Outcome at the end.

There are no requirement changes and no golden or fixture changes.

## Order

1. Commit: the seam, `PressF1`, the new theory, `window.md`, ADR 0049, the CHANGELOG and the
   plan. It is one small change, so one commit.

## Verification

- The held-Shift probe runs again on the new build: `keyprobe.exe hold explorer dotnet test ...`
  with the filter `HelpTests|WindowLoggingTests`. Every test must pass, 16 plus the 4 new cases.
  - It runs only after the same guard: idle at least 60 s and Explorer in front.
  - If the owner is at the PC, the guard blocks it, and that is reported.
- The mutation above is shown red, then put back.
- The gate: `powershell -NoProfile -ExecutionPolicy Bypass -File <worktree>\WCS_Copy\scripts\verify.ps1`.
- Reviews:
  1. A subagent reviews the whole branch, and its findings are applied.
  2. A second subagent reviews only the fix commit.
- Then the merge is asked of the owner. It runs only at their word, with
  `git -C E:/Photografie/Code merge --no-ff --no-edit claude/Make-the-CopyWcs-F1-tests-independent-of-the-keyboard`,
  then `git worktree remove` and `git branch -d`. Nothing is pushed.
- Memory: update `copywcs-f1-tests-keyboard-task.md` and its line in `copywcs-task-notes.md`.
- Follow-up, not done here: ImageVisualCompare reads `Keyboard.Modifiers` for F1, H, F, M and
  Ctrl+O, the same flaw in its press tests. It gets a task card after the merge.

## Outcome

Done on 2026-11-25, on the branch, in one commit: the seam `MainWindow.ReadModifiers`, `PressF1`
taking the window and the keys held, `R039_F1WithAModifierHeldIsNotTheHelpKey` (four cases),
`window.md`, ADR 0049 and the CHANGELOG's `Internal` line. The gate ends at 440 core tests and
113 window tests.

What was shown:

- With the key handler made to ignore the modifiers (`IsHelpKey(e.Key, ModifierKeys.None)`) for
  one run, the four cases of the new test failed and the other 16 tests of `HelpTests` and
  `WindowLoggingTests` passed; put back with `cp` and `touch`, all 20 passed.
- The held-Shift probe was not run again: its guard found the PC in use (idle 47 s, then 0 s with
  WinRAR in front), so no key was sent. In its place, the default of `ReadModifiers` was made to
  answer `Shift` for one run, as a Shift held on the PC would have before: all 113 window tests
  passed, so none reads the default. Put back with `cp` and `touch`.

Where the work left the plan, after the review of the branch (a subagent, 2026-11-25):

- `window.md` gives no history of the change and no measurement: the sentence the plan asked for
  ("until 2026-11-25 the tests read the PC's keyboard ...") repeated ADR 0049, which a design
  note may not, so it ends at "(ADR 0049)".
- ADR 0049 lists a third rejected option, each test waiting until no modifier is held, considered
  while the ADR was written and not put to the owner, and says so.
- "A future test cannot forget it" holds only for a test that presses through `PressF1`; ADR
  0049 says that, and that nothing stops a test raising its own key event or a new handler
  reading `Keyboard.Modifiers`.
- The follow-up for ImageVisualCompare is wider than the plan says: its `CompareView` reads
  `Keyboard.Modifiers` too, for Ctrl+0 and Ctrl+1, and for Shift with Left and Right and with
  the wheel. Of its tests, those that press F1 and M through the main window's handler depend
  on the PC's keyboard; no test presses the other keys through a handler.
- The review's other points were applied as they came: two wraps, the ADR's title made as short
  as its file name, the `ReadModifiers` summary saying "by default", and this Outcome's count of
  the 16 tests.

The review also noted that the Alt case of the new theory tests only the modifier check: WPF
gives a real Alt+F1 as `Key.System`, which the handler does not take as F1 either. Nothing was
changed for it.

After the review of the fixes (a second subagent, 2026-11-25, on 256d446a): the follow-up's list
of ImageVisualCompare's keys was short of Ctrl+0 and Ctrl+1, and said that all its tests of
those keys depend on the keyboard, where only those of F1 and M do; both were corrected in ADR
0049 and above. The list of copied files in `window.md` was refilled, and the Alt sentence above
reworded.
