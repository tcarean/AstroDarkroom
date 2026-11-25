# 0078. Ctrl+0 and Ctrl+1 zoom with Ctrl alone

Date: 2026-11-24
Status: accepted 2026-11-24
Supersedes: 0075 in part (the surface's `Ctrl+0` and `Ctrl+1` keeping any chord with Ctrl)

## Context

ADR 0075 made `Ctrl+O` open a pair only with Ctrl alone and left the comparison surface's
`Ctrl+0` (Fit) and `Ctrl+1` (100%) as they were: `CompareView.OnKeyDown` took them with any set
of modifiers that held Ctrl (`Keyboard.Modifiers.HasFlag(ModifierKeys.Control)`), so
`Ctrl+Shift+0` fitted and `AltGr+1`, which Windows reports as Ctrl and Alt, went to 100 %. The
window then kept two rules for modifiers. On 2026-11-24 the owner chose, of two, to align them.

## Decision

`Ctrl+0` and `Ctrl+1`, on the main row of digits or the keypad, act only when Ctrl is the one
modifier held: `CompareView.IsFitChord` and `IsActualSizeChord`, `modifiers ==
ModifierKeys.Control`, to which `OnKeyDown` hands `Keyboard.Modifiers`. Any other chord with the
two digits is left to the window, as a digit without Ctrl already was.

## Alternatives rejected

- **Leaving them.** Nothing breaks, but `AltGr` with a digit types a character on some layouts,
  and the window would keep one rule for `Ctrl+O` and another for its neighbours.

## Consequences

- `+`, `−` and the arrows still take any modifier, `Shift` choosing the arrows' 10-pixel step;
  they are not chords with Ctrl.
- Guard: `CompareViewTests.R063_Ctrl0AndCtrl1_ZoomWithCtrlAlone`, on the two checks, since a
  test cannot hold a modifier down. (Restated 2026-11-26: since ADR 0081 a test can, by marking
  the key in the test thread's own key state; the guard stays as it is.)

Source: docs/review/2026-11-13-code-review.md (Cleanup); src/ImageVisualCompare.Wpf/Controls/CompareView.xaml.cs.
