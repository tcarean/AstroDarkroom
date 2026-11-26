# 0075. Ctrl+O opens a pair with Ctrl alone

Date: 2026-11-23
Status: accepted 2026-11-23; the surface's `Ctrl+0` and `Ctrl+1` keeping any chord with Ctrl superseded by 0078

## Context

`MainWindow.OnPreviewKeyDown` took `O` with any set of modifiers that held Ctrl as the open
shortcut (`Keyboard.Modifiers.HasFlag(ModifierKeys.Control)`), while `H`, `F`, `M` and `F1` ask
for no modifier at all. So `Ctrl+Shift+O`, `Ctrl+Win+O` and `AltGr+O`, which Windows reports as
Ctrl and Alt, opened a pair too; on some keyboard layouts AltGr with a letter types a character.
The review of 2026-11-13 listed it in its cleanup section
(`docs/review/2026-11-13-code-review.md`), and the owner took it into the task of 2026-11-23
with CR-028 and CR-029.

## Decision

`Ctrl+O` opens a pair only when Ctrl is the one modifier held (`MainWindow.IsOpenChord`,
`modifiers == ModifierKeys.Control`). Any other chord with `O` is left to WPF, as before for a
chord without Ctrl.

## Alternatives rejected

- **Leaving it.** Nothing breaks, but `AltGr+O` would open the file dialogs for a key the
  user meant as a character, and the window's shortcuts would keep two rules for modifiers.

## Consequences

- `Ctrl+Shift+O`, `Ctrl+Alt+O` (and so `AltGr+O`) and `Ctrl+Win+O` do nothing in the window.
- The surface's `Ctrl+0` and `Ctrl+1` still take any chord that holds Ctrl, as do `+`, `−` and
  the arrows any modifier (`CompareView.OnKeyDown`); they were not part of this change.
- Guard: `MainWindowTests.R063_CtrlO_OpensAPairWithCtrlAlone`, on the check the window hands
  `Keyboard.Modifiers` to, since a test cannot hold a modifier down. (Restated 2026-11-26: since
  ADR 0081 a test can, through the window's `ReadModifiers` or by marking the key in the test
  thread's own key state; the guard stays as it is.)

Source: docs/review/2026-11-13-code-review.md (Cleanup); src/ImageVisualCompare.Wpf/MainWindow.xaml.cs.
