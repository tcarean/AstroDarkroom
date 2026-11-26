# 0131. The map's left column scrolls as a whole only when the cloud list would have no room

Date: 2026-11-26
Status: accepted 2026-11-26

## Context

The left column of the dust / sky map (R-130) holds the five legends, the clouds' box, the
definition, a heading, a note and two buttons, docked to the top with no scroll bar, and under
them the list of clouds, which got what was left and scrolled by itself. Measured on 2026-11-26
on the reference frame (114 clouds, 2177 px of rows) and on `Orion_with_WCS.fit`, the window's
content laid out off screen at the client size of a maximised window (CR-034 of the code review
of 2026-11-13):

| Client size | Screen | Legends (English / Romanian) | Left for the list |
| --- | --- | --- | --- |
| 1920 x 1009 | Full HD at 100 % | 693 / 659 px | 284 / 318 px |
| 1536 x 793 | Full HD at 125 % | 693 / 659 px | 68 / 102 px |
| 1280 x 649 | Full HD at 150 % | 693 / 659 px | 0 / 0 px, and the legends' own end cut |
| 1366 x 697 | 1366 x 768 at 100 % | 693 / 659 px | 0 / 6 px |

The list is the one place the window names every cloud with its L\*, target and patch count.
On 2026-11-26 the owner chose, of the two ways to give it room: the column scrolls as a whole
only when it must.

## Decision

- When the column is high enough for the legends and for `MapWindow.CloudListMinHeight` of the
  list, 150 px, about eight rows of 19 px, nothing changes: the legends stay in place and the
  list scrolls by itself.
- When it is not, the column gets the height it needs (the legends plus those 150 px) and a
  scroll bar of its own; the list keeps its 150 px and still scrolls inside them.
- A list shorter than 150 px (two clouds, none) counts with its own height, so a short list
  does not make a column scroll that would hold it.
- The column's texts have the same width in both states: the bar takes the place of the
  column's right margin, which is as wide as the bar when the bar is the wider of the two.
  The legends are 1 px narrower than before (266 for 267) and wrap as they did.

`MapWindow.FitColumn` decides at every size change of the column, of the legends and of the
rows; the 150 px is a layout figure of the view, not a threshold of the analysis.

## Alternatives

- **One scroll bar for the whole column, always.** Simpler, and right on a low screen; on a
  high one the legends and the `All` / `None` buttons leave the screen as soon as the list is
  read, 2177 px of it on the reference frame, where today they stay.
- **Shorter legends** (the explanations moved into tooltips). It would free most of the 650 px,
  but the legends are the map's explanation, each beside the box that shows its layer (ADR 0078 put them in plain words).
- **A scroll bar's visibility left to WPF** (`Auto`) with the bar inside the column's width. The
  bar would take 17 px from the texts when it shows, the legends' fixed-width lines would lose
  their ends, and the legends' height, which decides whether the bar shows, would change with it.

## Consequences

- Measured after, the same frames and sizes: at 1920 x 1009 the list has 284 / 318 px and the
  column does not scroll, as before; at 1536 x 793, 1280 x 649 and 1366 x 697 the list has
  150 px and the column scrolls by 82 / 48, 226 / 192 and 178 / 144 px. On `Orion_with_WCS.fit`
  (two clouds, 38 px of rows) the column scrolls only at 1280 x 649 and 1366 x 697, by 58 / 71
  and 10 / 23 px.
- On a low screen the mouse wheel over the list scrolls the list, and over the legends the
  column: two bars side by side, the price of keeping the layout a high screen has. A list with
  nothing to scroll (two clouds, all in view) hands the wheel to the column
  (`MapWindow.ListWheel`); WPF's list would take it and move nothing. A list at its end keeps
  the wheel, as any list does.
- Guards: `MapWindowLayoutTests.R130_TheColumnScrollsWhenTheCloudListWouldHaveNoRoom` (seven
  cases of clouds and window size), `R130_TheColumnsCaseIsInTheFixture` and
  `R130_TheWheelOverAListWithNothingToScrollMovesTheColumn`.
