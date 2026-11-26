# Make ImageVisualCompare's key tests independent of the PC's keyboard

Date: 2026-11-25. The owner's answers of that day are below; both are the recommended option.

*Note (2026-11-25, as the worktree was made): the branch is
`claude/Keep-the-IVC-key-tests-off-the-PCs-keyboard`, its worktree
`ImageVisualCompare/.claude/worktrees/Keep-the-IVC-key-tests-off-the-PCs-keyboard`. Under the
name below, `git worktree add` failed ("Could not reset index file"): the repository's longest
path, 154 characters, under that folder passes Windows' 260, so the name was shortened.*

## Context

CopyWcs's window test R035 failed once in a gate. The cause, measured on 2026-11-25:
- Its F1 handler read `Keyboard.Modifiers`, which calls Win32 `GetKeyState`.
- `GetKeyState` follows the PC's real keyboard even on the tests' STA thread, whose windows are
  never shown.
- With one Left Shift held, 5 of its 16 F1 tests failed.

The fix was merged there as bfc8ccec (CopyWcs ADR 0049): a seam `ReadModifiers` that the tests
set.

ImageVisualCompare has the same flaw:
- `MainWindow.OnPreviewKeyDown` (`src/ImageVisualCompare.Wpf/MainWindow.xaml.cs:185-213`) reads
  `Keyboard.Modifiers` for Ctrl+O (`IsOpenChord`), H, F, M and F1.
- `MainWindowTests` press F1 and M through it (helpers `Press` and `PressF1`, `:1324-1346`):
  - `R066_F1AndHelp_OpenTheManualAtTheSectionOfTheViewOnScreen`
  - `R066_F1UnderTheLoadingVeil_OpensOpeningAPair`
  - `R066_AHeldF1_OpensTheManualOnce`
  - `R067_M_HidesTheMinimapAndTheZoomBadge_AndShowsThemAgain`
  - `R067_AHeldM_ActsOnce`
- So each of those five fails whenever a modifier is held on the PC while it runs.
- `Controls/CompareView.xaml.cs` also reads `Keyboard.Modifiers`: in `OnKeyDown` (`:501`, Ctrl+0,
  Ctrl+1, Shift with Left and Right) and in its wheel handler (`:347`). No test's result depends
  on those reads: the one key test there, `R063_UpAndDown_...`, presses Up, Down and Tab.

**Measured on 2026-11-25:**
- A probe in the scratchpad (`scratchpad\keyprobe`, mode `set`) builds an STA thread running a
  dispatcher, with a window never shown, as the tests do.
- On that thread it marks Shift down with `SetKeyboardState`; no input is sent.
- `Keyboard.Modifiers` then read `Shift`, still `Shift` 1.3 s later, and `None` once the saved
  state was put back.
- So a test can make the PC's keyboard look held on its own thread, without touching the
  owner's desktop.

## The owner's answers (2026-11-25)

1. The seam goes on the main window only. `CompareView` keeps reading the keyboard, and the ADR
   says that a future test of its keys needs the same seam.
2. A test simulates a modifier held on the PC with `SetKeyboardState` on the test thread. It
   checks that F1 and M still act as with no key held. It is red on today's code first.

## Setup

- Branch `claude/Make-the-ImageVisualCompare-key-tests-independent-of-the-keyboard`, from `main`
  (bfc8ccec).
- Worktree `ImageVisualCompare/.claude/worktrees/Make-the-ImageVisualCompare-key-tests-independent-of-the-keyboard`:
  `git -C E:/Photografie/Code worktree add ImageVisualCompare/.claude/worktrees/<name> -b claude/<name> main`
- The project is `<worktree>\ImageVisualCompare`. Builds, tests and the gate run only there,
  with full paths and no `cd`.

## Step 1: the failing test first

In `tests/ImageVisualCompare.Tests/MainWindowTests.cs`:
- A helper `ModifiersHeldOnThisThread(params byte[] virtualKeys)`, an `IDisposable`:
  - It saves the thread's key state with `GetKeyboardState`, marks the keys down and calls
    `SetKeyboardState`.
  - Dispose puts the saved state back.
  - Its P/Invokes are `DllImport`s, as in `DecodeThreadTests.cs:148-156`.
- `R066_AModifierHeldOnThePc_LeavesF1AsWithNoKeyHeld`:
  - On a window over a stalled loader, with Shift (`VK_SHIFT`, `VK_LSHIFT`) marked held on the
    test thread.
  - It asserts that `Keyboard.Modifiers` reads Shift, so the simulation took.
  - Then F1 pressed on the surface is handled and opens `#opening-a-pair`'s section, or
    whichever section the window shows with no pair; the test reads it from `Manual`, as the
    existing tests do.
- `R067_AModifierHeldOnThePc_LeavesMAsWithNoKeyHeld`: the same for M, which hides the overlays.
- Run both on today's code: they must fail, and the output goes into the Outcome.

## Step 2: the seam

**`src/ImageVisualCompare.Wpf/MainWindow.xaml.cs`**
- Add `internal Func<ModifierKeys> ReadModifiers { get; set; } = () => Keyboard.Modifiers;`.
- Its summary: by default the keyboard's, which follows the PC's real keyboard even on a thread
  whose window is not shown; a test replaces it (ADR 0081).
- `OnPreviewKeyDown` reads `ModifierKeys modifiers = ReadModifiers();` once, at its top, and
  uses it in the four branches. Today it reads `Keyboard.Modifiers` in each branch it reaches;
  the keys and the outcome are the same.
- `IsOpenChord`'s `<param name="modifiers">` names `ReadModifiers`.

**`MainWindowTests`' helpers**
- `Press(MainWindow window, UIElement target, Key key, bool isRepeat = false, ModifierKeys held = ModifierKeys.None)`
  sets `window.ReadModifiers = () => held` before it raises the key.
- `PressF1(window, target, isRepeat)` likewise.
- Every caller passes its window. That is 15 presses at `:976-1179`, plus the two new tests.
- `KeyDown`, which raises the bubbling `KeyDownEvent` on the surface and never reaches
  `OnPreviewKeyDown`, is unchanged.
- Each summary says that the keys held are the test's, never the PC's.

**New theories, through the handler** (as in CopyWcs's `R039_F1WithAModifierHeldIsNotTheHelpKey`)
- `R066_F1WithAModifierHeld_OpensNothing`, over Shift, Control, Alt and Windows: not handled,
  nothing opened; then, with none held, it opens once.
- `R067_MWithAModifierHeld_HidesNothing`, over the same four: not handled, and
  `OverlaysHidden` stays false; then, with none held, it hides.
- Shown able to fail: for one run, the handler is made to ignore the modifiers
  (`ModifierKeys modifiers = ModifierKeys.None;`). Both theories must go red. The file is put
  back with `cp` and `touch`.

The step 1 tests then pass. They are run again under the same mutation as a check: they stay
green, since they hold no key through the seam.

## Docs and records

- `docs/design/shell.md`, the paragraph on `OnPreviewKeyDown`:
  - The modifiers come from `ReadModifiers`.
  - "which `MainWindowTests` calls with the modifiers a test cannot press" becomes what is true
    now.
- `docs/design/testing.md`, the paragraph on pressing F1 and M:
  - The helpers set the keys held.
  - The `SetKeyboardState` tests simulate a key held on the PC.
- `docs/design/rendering.md:186`: `CompareView` still hands `Keyboard.Modifiers` to the chords.
  The note says that no test presses those keys through the handler, and names ADR 0081.
- `docs/decisions/0081-the-main-window-reads-the-modifier-keys-through-a-seam.md`, new, accepted
  2026-11-25. It holds:
  - Context: CopyWcs's measurement, IVC's five tests, the `SetKeyboardState` probe.
  - Decision: the owner's two answers.
  - Alternatives rejected, each with why: the seam on `CompareView` too; the event's own fake
    `KeyboardDevice`; leaving it as it is; the helpers clearing the thread's key state with
    `SetKeyboardState` and no seam. The last one races the real keyboard, whose changes reach
    the thread's state as the CopyWcs probe saw.
  - Consequences: `CompareView`'s reads stay, and no requirement changes.
- `CHANGELOG.md`: one `Internal` line.
- This plan, saved as `docs/plans/2026-11-25-make-the-key-tests-independent-of-the-keyboard.md`,
  gets an Outcome at the end.
- No requirement changes: R-063, R-066 and R-067 already say "without a modifier".

## Verification

- Step 1's two tests are red before the seam and green after it.
- Both new theories go red under the mutation.
- The whole gate: `powershell -NoProfile -ExecutionPolicy Bypass -File <worktree>\ImageVisualCompare\scripts\verify.ps1`.
- One more check, for one run: the default `ReadModifiers` made to answer `Shift`. Every
  `MainWindowTests` and `WindowLoggingTests` test must pass, then the file is put back.
- The rule "Run the application" (`docs/skills.md`, `/wrap-up` step 9): the WPF layer changes.
  - The application is launched once on the real pair, from the main checkout's
    `tests/testdata/large/` paths, given on the command line.
  - The run's log is read: first line, `load done`, `exit 0`, no unmeant `ERROR`.
  - This happens only when the owner is not using the PC. The check is idle of at least 60 s by
    `GetLastInputInfo` and nothing but Explorer or the lock screen in front.
  - Otherwise it is reported as not done, and the owner is asked.
- Reviews:
  1. A subagent reviews the whole branch, and its findings are applied.
  2. A second subagent reviews only the fix commits.
- Then the merge is asked of the owner. It runs only at their word, with
  `git -C E:/Photografie/Code merge --no-ff --no-edit claude/<name>`, then `git worktree remove`
  and `git branch -d`. Nothing is pushed.
- Memory: a task note, and its line in `ivc-task-notes.md`.
- Follow-up to mention, not done here: CopyWcs could take the same `SetKeyboardState` test.

## Outcome

Done on 2026-11-25, on the branch: the seam `MainWindow.ReadModifiers`, read once at the top of
`OnPreviewKeyDown`; `Press` and `PressF1` taking the window and the keys held (13 presses changed);
the two `..._AModifierHeldOnThePc_...` tests with the helper `HeldOnThisThread`; the two theories
`R066_F1WithAModifierHeld_OpensNothing` and `R067_MWithAModifierHeld_HidesNothing`; `shell.md`,
`testing.md`, `rendering.md`, ADR 0081 and the CHANGELOG's `Internal` line.

What was shown:

- The two `..._AModifierHeldOnThePc_...` tests, written first and run on the code before the seam:
  both failed with `Assert.True() Failure` on the press, after their check that
  `Keyboard.Modifiers` read `Shift` had passed. With the seam, both pass.
- With the handler made to ignore the modifiers (`ModifierKeys modifiers = ModifierKeys.None;`)
  for one run, the eight cases of the two theories failed and the other 67 tests of
  `MainWindowTests` and `WindowLoggingTests` passed, the two `..._AModifierHeldOnThePc_...` tests
  among them. Put back with `cp` and `touch`.
- With the default of `ReadModifiers` made to answer `Shift` for one run, all 775 tests outside
  `Category=Validation` passed, so none reads the default. Put back with `cp` and `touch`.
- After the review's fixes below, with `Press` made not to set `ReadModifiers` for one run, both
  `..._AModifierHeldOnThePc_...` tests failed; put back with `cp` and `touch`, both passed.

Where the work left the plan, after the review of the branch (a subagent, 2026-11-25, on
97ad6a76):

- The presses changed are 13, not the 15 the plan counts at "Every caller passes its window".
- The helper is `HeldOnThisThread`, not `ModifiersHeldOnThisThread`. It marks every other
  modifier up as well as Shift down, so that a Ctrl, Alt or Windows key someone holds on the PC is
  not in the state the two tests check; a modifier going down or up in the instant between the
  mark and their check still reaches it, which ADR 0081 says. Its restore asserts that
  `SetKeyboardState` succeeded.
- The plan's Context says "5 of its 16 F1 tests failed" of CopyWcs: the 16 were all the tests of
  its two classes, and the 5 every one that presses F1. ADR 0081 says so.
- `testing.md` names the mechanism and ADR 0081, not the tests and what each holds, which the ADR
  lists; `rendering.md` says that `CompareView.OnKeyDown` reads the keyboard for every key, but
  that no test's result depends on it, in place of "none reads the PC's keyboard there".
- Two test comments that still said a test cannot set the modifiers (the `IsOpenChord` theory's
  and `CompareViewTests`' chord theory's) now say how the checks are called; ADR 0081 notes that
  the reason ADR 0075 and ADR 0078 give for their guards no longer holds.
- The CHANGELOG line went to the end of `Internal`, which lists oldest first.

After the review of the fixes (a second subagent, 2026-11-26, on cb5c3b04): `ReadModifiers`'
summary now says that no press through the tests' `Press` reads the PC's keys, where it said no
test did; ADR 0075 and ADR 0078 carry a dated note that a test can now hold a modifier down; the
surface's one test whose key reaches `OnKeyDown` is named as such, in `rendering.md` and ADR
0081; ADR 0081 says the two simulation tests show the failure for Shift only, and the CHANGELOG
line says "would fail"; the helper's summary says it clears modifiers, not every key, and that
clearing a modifier really held on the PC was not measured; `testing.md` says the helper marks
every other modifier up; wraps. Left as it is: the restore's assertion in `Dispose`, which would
hide the body's own failure only if the restore failed too.

The rule "Run the application" (2026-11-26, at 34e75d17, the PC locked and idle 9 minutes): the
Release build of the worktree, started on `de_printat.png` and `de_printat_PRINT_preview_16bit.tif`
from the main checkout's `tests/testdata/large/`, wrote its first line, `load done mode=Linear
padded=no canvas=5938x3888 ... in 4164 ms`, no `ERROR`, and `exit 0 after 33.9 s` once its window
was closed. A screenshot by `PrintWindow` showed the title bar and a white client area, as a
WPF window on a locked session draws nothing; UI Automation read the window instead: both file
names, the toolbar, `24%`, the status bar `5938 × 3888  ·  A 16-bit RGB  ·  B 16-bit RGB` and
the hint line. No key was pressed in it.
