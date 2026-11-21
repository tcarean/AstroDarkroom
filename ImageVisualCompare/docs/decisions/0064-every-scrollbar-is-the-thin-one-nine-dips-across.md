# 0064. Every scrollbar is the theme's thin one, 9 DIPs across, WPF's minimum cleared

Date: 2026-11-21
Status: accepted 2026-11-21

## Context

The review of 2026-11-13 listed CR-018 (`docs/review/2026-11-13-code-review.md`): the dialog's
message sits in a `ScrollViewer` at most 440 DIPs high, and `Theme.xaml` styled no scrollbar but
the comparison surface's two, each by its key, so a longer message, a codec's error text say,
scrolled behind WPF's own bar: light, with an arrow at each end, in a dialog that is dark
whatever the system theme (ADR 0018).

Fixing it showed something the review had not seen. WPF's own style for a scrollbar, which lies
under any style of the theme, sets a minimum of 17 DIPs across (the system's scrollbar width),
and a minimum beats a width. Measured on 2026-11-21 on the elements' values:
`ThinVerticalScrollBar` set `Width` 9 and the bar was 17 wide, `MinWidth` 17 coming from WPF's
style; the horizontal one the same in height. So the surface's two bars were 17 DIPs across,
not the 9 of ADR 0019, hiding 17 DIPs of the image at the right and at the bottom where that
ADR counts 9, and the two overlapped by 7 DIPs in the bottom-right corner, since their margins
were laid out for 9.

The owner chose on 2026-11-21, of three (every bar at 9 as meant; every bar at 17, the dialog's
included; the dialog now and the surface's width as an entry of its own).

## Decision

The two thin styles clear the minimum (`MinWidth` 0, `MinHeight` 0), so the surface's bars are
9 DIPs across, as ADR 0019 says. Their templates, a track with a thumb and nothing else, are
keyed, and an implicit `ScrollBar` style built on the vertical style gives every scrollbar that
has no style of its own the same bar, the horizontal template and 9 DIPs of height when the
scrollbar lies flat. The dialog's message scrolls behind it.

## Alternatives rejected

- **Every bar at 17, the dialog's included.** Nothing would change on the image, but 8 DIPs at
  each of two edges stay hidden behind chrome, which the theme exists to keep to the least, and
  ADR 0019 would stay wrong about what is on screen.
- **The dialog now, the surface's width as an entry of its own.** The same two setters would be
  written twice, and the dialog's bar would be made 17 only to be made 9 again.
- **The thin style set on the dialog's `ScrollViewer` alone.** It mends the one bar there is;
  the next `ScrollViewer`, or a list, would get WPF's light bar again.

## Consequences

- The surface's bars hide 9 DIPs of the image at the right and at the bottom, 8 less than
  before, and meet without overlapping. A thumb 9 DIPs wide is a smaller target for the mouse;
  the wheel, the keys and the minimap move the view as before.
- A scrollbar added later, in a list or a `ScrollViewer`, is the thin one without a style of its
  own; one that needs another look names its style.
- Guards: `CompareViewTests.R043_TheTwoBars_AreNineDipsAcross_AndMeetWithoutOverlapping`,
  `MessageDialogTests.R062_ALongMessage_ScrollsBehindTheThemesThinBar` and
  `R062_AHorizontalScrollBar_GetsTheThinBarLyingFlat`, each seen at 17 before the fix.

Source: docs/review/2026-11-13-code-review.md (CR-018); src/ImageVisualCompare.Wpf/Theme.xaml;
src/ImageVisualCompare.Wpf/MessageDialog.xaml; src/ImageVisualCompare.Wpf/Controls/CompareView.xaml.
