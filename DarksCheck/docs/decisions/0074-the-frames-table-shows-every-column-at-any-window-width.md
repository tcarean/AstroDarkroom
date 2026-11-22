# 0074. The frames table shows every column at any window width

Date: 2026-11-22
Status: accepted 2026-11-22

## Context

The Frames tab (`FramesView`) is the frames table beside three charts, in two columns of three
and two fifths of the tab (minimum widths 620 and 360 px). The table had twelve fixed columns
that add up to 792 px, then a thirteenth that took what was left: the table's note in the
header, the reason a frame was skipped or could not be read in its row. Nothing scrolls
sideways. The code review of 2026-11-13 (CR-024, `to measure`) added the widths up and found
them wider than the table at the window's own design size.

Laid out on 2026-11-22 (the real window's content with the synthetic session, a throw-away test
kept outside the repository). With their 4 px left margin the columns need 796 px:

| Window | Table has | Out of sight |
|---|---|---|
| 1360 wide | 752 px | `>20` (4 px of its 48 left), the note, every reason of a skipped or unread frame |
| 1180 wide (the minimum) | 644 px | `light` (8 px left), `side`, `>20`, the note, the reasons |
| content 1904 wide (a maximised window on a 1920 screen, about) | 1088 px | none; the note has 292 px |

So at the window's design size a count was missing from every row, and a dark that could not
be read showed its number and its name and nothing else.

## Decision

Every column fits, with no bar to scroll sideways (R-130). The owner chose it on 2026-11-22, the
option recommended.

1. The `file` column goes from 170 to 130 px: 17 characters of the table's font, where the
   camera's names have 12 (`DSC_0001.NEF`). The twelve columns then add up to 752 px.
2. The thirteenth column goes. A frame's reason stands on a line of its own under the frame's
   cells, across the columns, wrapped, as the note of a frame off the end of the series already
   does; the table's note stands under the title, wrapped.
3. The table's column of the tab is at least 806 px: 752 of columns, 4 of margin, 17 that the
   rows' viewer gives its scroll bar (measured in the layout; the plan counted the 11 px the
   theme draws the bar with, and the test of R-130 showed the cells 3 px out of the rows' view),
   30 of the card's padding and border make 803. The charts' column is at least 318 px (it was
   360): at the minimum window width the tab leaves 1124 px for the two.

## Alternatives rejected

- **A horizontal scroll bar under the table.** Nothing else changes, but the columns on the
  right and the reason of an unread frame, the one thing to read about it, would show only
  after scrolling. Put to the owner as the second option.
- **A `file` column that gives way** (a `*` column with a minimum). The header's grid and the
  rows' grids are measured against different widths once the rows' scroll bar shows, 17 px
  apart, so the cells would leave their headers.
- **A wider minimum window.** 1180 px was set for the top bar (ADR 0061); the table fits in
  it.

## Consequences

- A file name over 17 characters is cut in the table, with `…`, where one up to 23 used to
  fit; the whole name is in the cell's tooltip.
- On a window under about 1400 px wide the charts are narrower than before. Measured on the
  fixed view: their column is 318 px at the minimum width, where it had 450, and 498 px at
  1360, where it had 522.
- At every width, the widest included, a frame that was skipped or could not be read now takes
  two lines, its reason under its number and name. It used to take one at every width, its
  reason in the thirteenth column at the right end of its line, in sight only on a window over
  about 1440 px. A library of 200 darks read with the cap at 60 has 140 such frames. Seen at the
  review of the branch: such a frame has no figure in its cells, so its reason could stand on
  its own line from the `time` column on, as the console writes it. The question was put to the
  owner on 2026-11-22 and closed unanswered, so the choice above stands; it is said again with
  the merge proposal.
- The note moves from the right of the header row, where a wide window showed its first 292 px,
  to a line under the title, whole.
- The two minimum widths, 806 and 318 px, add up to exactly the 1124 px the minimum window
  leaves the tab's two columns, and the table has 3 px to spare. The 17 px of the scroll bar are
  Windows' own scroll bar width, 17 at its default setting: the theme's style sets the bar's
  `Width` to 11, but the control's default style keeps a `MinWidth` of the system's width, and
  the minimum wins (measured at the third review of the branch: `Width` 11 from the style,
  `MinWidth` 17 from the default style, `SystemParameters.VerticalScrollBarWidth` 17, 17 px
  taken from a viewer of 400). On a system set to wider scroll bars the rows' view is narrower
  by the difference, and past the 3 px it cuts into the last column's margin. The cure is a
  `MinWidth` in the theme's style, a file that is LightsCheck's to change first: the review
  list's CR-085.
- `WindowSmokeTests` lay the tab out at the two widths, in both languages, with the rows'
  scroll bar showing, a dark that cannot be read and frames the cap skipped.
