# 0072. The main window is at least 1180 wide

Date: 2026-11-23
Status: accepted 2026-11-23

## Context

The toolbar is a grid of two columns: the pair label (`A.png  Change A…  vs  B.tif  Change B…`)
in `*`, clipped, and the tools on the right in `Auto`, which take the width they ask for. The
label gives up its names' width down to `PairLabelLayout.MinName` each and no further (ADR 0048);
past that floor it is cut at the column's edge, and the last thing in it is `Change B…`. The
window had no smallest width. The review of 2026-11-13 got CR-029 added on 2026-11-21
(`docs/review/2026-11-13-code-review.md`): at a window 960 wide, half of a 1920 screen,
`Change B…` had none of its 101 DIPs on screen.

Measured on 2026-11-23 on the real window, never shown, laid out at every client width from
1400 down: the tools need 717.1 DIPs in English and 779.6 in Romanian; with a long name, both
`Change` buttons and `About` are whole from a client of 1081 in English and 1153 in Romanian
(1055 and 1127 with two short names). A window 1100 wide has a client 1084 wide: the frame is
16 DIPs at display scale 1, and `MinWidth` counts it. So the window needs 1097 in English and
1169 in Romanian. Taking the word `Navigation` away would give 67.7 or 57.4 DIPs, far from what
a window 960 wide lacks.

The owner chose on 2026-11-23, of three: a `MinWidth` of 1180, as DarksCheck's window has; the
toolbar on two rows when the names do not fit beside the tools; or a `MinWidth` set per language
at start-up.

## Decision

`MainWindow` has `MinWidth="1180"`, its frame included: a client of 1164, 11 DIPs more than the
Romanian toolbar needs. Nothing else in the toolbar changes.

## Alternatives rejected

- **The toolbar on two rows.** It would reach down to the tools' own width, about 760 in English
  and 820 in Romanian, still with a smallest width below that; but the image would lose a row's
  height whenever the window is narrow, and the layout would be new code with tests of its own.
- **A smallest width per language**, 1100 in English and 1170 in Romanian, set from code once
  the language is chosen. It gives the English window 80 DIPs more to narrow, for a number set
  in two places instead of one.

## Consequences

- The window cannot be narrower than 1180: on a 1920 screen it no longer snaps to half the
  screen. Maximised, as it starts (R-060), nothing changes on a screen at least 1180 DIPs wide.
- A screen narrower than that, such as 1920 pixels at a display scale of 175 % (1097 DIPs) or
  1366 at 125 % (1093), cannot hold the window: it would be wider than the screen even
  maximised, and the right end of the toolbar (`Help`, `About`), the zoom badge, the vertical
  scrollbar and the version and copyright would lie past the screen's edge. Before, on those two
  screens, the Romanian toolbar cut `Change B…` and the English one fitted whole (its need, a
  client of 1081, is below theirs), so in English the change is only a loss there. Not seen,
  only expected from how a window's smallest size is kept: this PC's screens are 1920 pixels at
  100 %.
- The status bar's narrowest case is now 1180 wide; there, measured on 2026-11-24, the hint and
  the memory have no room left and the padded pair line of R-050 is trimmed to 403 of its 419
  DIPs (R-054's example).
- A wider text in the toolbar, a new button or a longer Romanian word, can bring the cut back:
  the guard is `MainWindowWidthTests.R065_AtTheNarrowestWindow_TheChangeButtonsAndTheToolsAreWhole`,
  in both languages, which lays the window out at `MinWidth` less the frame.

Source: docs/review/2026-11-13-code-review.md (CR-029); src/ImageVisualCompare.Wpf/MainWindow.xaml.
