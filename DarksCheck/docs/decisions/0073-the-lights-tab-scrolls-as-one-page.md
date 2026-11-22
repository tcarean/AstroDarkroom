# 0073. The Lights tab scrolls as one page

Date: 2026-11-22
Status: accepted 2026-11-22

## Context

The Match with lights tab (`LightsView`) was one grid of three rows: the card of the lights
from another folder and the row of check 2 with its chart took the height they needed, the
lights table what was left, with a scroll viewer for its rows alone. The code review of
2026-11-13 (CR-023, `to measure`) read that nothing around them scrolls, and estimated that the
check 2 card does not fit the window's own design size.

Laid out on 2026-11-22 (the real window's content with the synthetic session of six darks, three
biases, four lights and a partner, text in Display mode, a throw-away test kept outside the
repository). The tab is 673 px high in a window of 1360 x 820, 408 px at the minimum size of
1180 x 560:

| Window | Check 2 card needs (English / Romanian) | First row cut | Lights table gets |
|---|---|---|---|
| 1360 x 820 | 708 / 642 px of 470 left | `what is left` (row 6 of 9); the verdict is out of sight | 0 px |
| 1180 x 560 | 808 / 791 px of 205 left | `in the dark master` (row 2 of 9) | 0 px |
| content of 1904 x 1001 (a maximised window on a 1080-line screen, about) | 574 px of 705 left | none | 53 px for rows that need 68 |

So on any window that is not maximised the verdict of check 2 could not be read on its own tab,
and the lights table was never whole.

## Decision

The whole tab scrolls as one page, as Summary and Index do (R-129): one `ScrollViewer` around
the three rows, each taking the height it needs; the lights table shows all its rows and has no
scroll bar of its own. The owner chose it on 2026-11-22, the option recommended.

## Alternatives rejected

- **The page scrolls and the table keeps a fixed height with its own scroll bar** (about 300
  px). The table's header would stay in view, but there would be two scroll bars one inside the
  other, and the mouse wheel over the table would stop at the table's end instead of moving the
  page. Put to the owner as the second option.
- **Only check 2's card scrolls.** The table would still get whatever is left, nothing at the
  sizes above.

## Consequences

- With many lights the table's header row scrolls out of view while its lower rows are read;
  the column hints are then a scroll away. Accepted with the choice.
- The page's scroll bar takes 17 px of the tab's width when it shows: measured on the fixed
  view, the page is 1287 px wide inside the 1304 the tab leaves it at 1360 x 820. The check 2
  card is then that much narrower and, in Romanian, 34 px taller than it was (676 px for 642).
- On the content of a maximised window (1904 x 1001) the page is 872 px for 857 in view: the
  tab scrolls by 15 px where it used to show check 2 whole and cut the table.
- `WindowSmokeTests` lay the tab out at the two measured sizes, in both languages, and scroll it
  to its end.
