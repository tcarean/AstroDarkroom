# 0042. R-055's four cards are kept for a destination path of up to 80 characters

Date: 2026-11-24
Status: accepted 2026-11-24

## Context

R-055 set the window's minimum at 720 x 680 so that the outcome card keeps four cards in view in
the worst case the core gives with cards (ADR 0029). The third review of the branch that fixed the
tests' temporary folders, on 2026-11-24, found `R055_AtItsMinimumHeightTheCardsListShowsFourCards`
red with a long `%TEMP%`: the closing line `Copied 15 keys into <path>.` names the destination,
which the test wrote in its temporary folder, and a longer path takes more lines. Measured that
day at the minimum, `TMP` pointed at folders of growing length:

- lowercase `a` as the part that grows: four cards up to 81 characters, three from 82 to 130,
  two at 153;
- an ordinary mix (letters, digits, spaces) as that part: four at 80, three at 85;
- seven wide capitals (`W`, `M`) in the path: four at 75, three at 80;
- narrow `i`: four at 90, three at 100.

The line is in Segoe UI, whose letters differ in width, so the bound is the line's width: four
cards while it takes two lines. The Romanian line (`Copiate 15 chei in <path>.`) is a little
narrower: with the test's own path of 85 characters, English showed three cards and Romanian
four. The 680 minimum had been measured with the tests' path of 67 characters, 5 px above three
cards.

## Decision

R-055 keeps four cards for a destination path of up to 80 characters of ordinary letters, the
owner's choice of 2026-11-24 over the three alternatives below.
`R055_AtItsMinimumHeightTheCardsListShowsFourCards` runs the real copy and gives the closing line
an ordinary path of 80 characters through `RunCore`, so it no longer depends on how long this
PC's temporary folder's path is.

## Alternatives rejected

- **The path shown shortened in the middle** (`E:\Photografie\...\stacked.fit`, the whole path in a
  tooltip): four cards for any path, but the line would no longer show the whole path. Not the
  owner's choice.
- **A taller minimum.** No height covers every path, and a 1920 x 1080 laptop at 150 % has a
  work area of about 680 units (R-055).
- **The test left on the real temporary path.** It passed or failed with the PC's `%TEMP%`.

## Consequences

At the minimum height a longer path, or one with many wide capitals, leaves three cards, and
about 150 characters leave two; the list scrolls, and the window can be made taller. The test is
red if a font, a margin or the line's wording makes an 80-character ordinary path take a third
line.
