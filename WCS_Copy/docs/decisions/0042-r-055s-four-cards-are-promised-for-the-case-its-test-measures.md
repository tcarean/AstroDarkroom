# 0042. R-055's four cards are promised for the case its test measures

Date: 2026-11-24
Status: accepted 2026-11-24

## Context

R-055 set the window's minimum at 720 x 680 so that the outcome card keeps four cards in view in
"the worst case the core gives with cards" (ADR 0029). Its test measured that case with the
tests' fixture: sizes (100, 80) and (200, 80), 15 keys copied, the 4 `CD` keys dropped, and the
copy written in the tests' temporary folder, a 67-character path. On 2026-11-24 the test was found
red with a long `%TEMP%`, and the card was measured at the minimum (96 dpi, this PC). The card's
lines get 634 px; the two warnings, the drop line and the first closing line, `Copied 15 keys into
<path>.`, take one line each, the annotation reminder two, and the list then has 89 px, four
cards. A line wider than 634 px takes a second line, and the list has 72 px, three cards. Three of
those lines grow with real files:

- the size warning: with (6016, 4000) against (5800, 3900) it is 636 px in English, a second line,
  and 580 px in Romanian;
- the first closing line, which names the file written (the destination, or the new file): with
  the test's 80-character path it is 612 px in English and 601 in Romanian, and from 20 keys the
  Romanian says `de` (`Copiate 35 de chei in`, 620 px); a real Siril solve copies 61 or 72 keys
  (V-001). Its width follows the letters (Segoe UI): with the part of the path that grows made of
  lowercase `a`, four cards up to 81 characters and three from 82 to 130; with seven wide capitals
  (`W`, `M`) in it, three at 80; with narrow `i`, four at 90. WPF breaks the line before a
  backslash, so a longer path takes a second line, not more, unless a folder's name is long;
- the drop line, which names every key dropped.

So the worst case R-055 named was the fixture's case, not every copy's.

## Decision

R-055 promises four cards for the case its test measures, named in full: a forced copy of 15
keys, sizes of up to three digits, 4 keys dropped, and the file written at an 80-character path.
It says that a line longer on screen may leave three cards or fewer, the list then scrolling. The
owner chose this on 2026-11-24 ("The tested case only"), after a first answer that bounded the
path alone, which the review of the branch showed was not the whole truth. The test runs the real
copy and gives the first closing line the case's path through `RunCore`, so it does not depend on
the PC's temporary folder, and it asserts the rest of the case.

## Alternatives rejected

- **A bound on the path alone**, the owner's first answer: the size warning and the drop line grow
  with real files too, so the promise would still fail with any path.
- **The English size warning shortened** (`Continuing (--force).`): it would fit with four-digit
  sizes, but only that line, and the console prints it too.
- **The path shown shortened in the middle** (`E:\Photografie\...\stacked.fit`, the whole path in a
  tooltip): the line would no longer show the whole path, and the other lines still grow.
- **A taller minimum.** No height covers every drop line, and a 1920 x 1080 laptop at 150 % has a
  work area of about 680 units, which caps the minimum (R-055).
- **The test left on the real temporary path.** It passed or failed with the PC's `%TEMP%`.

## Consequences

At the minimum height a copy of real camera frames in English, a longer path, 20 keys or more in
Romanian with a long path, or many keys dropped can leave three cards or fewer; the list scrolls,
and the window can be made taller. The test is red if a font, a margin or a wording makes one of
the measured case's lines take a second line. The widths were measured at 100 % only; at 125 or
150 % Display mode rounds the glyphs to the screen's pixels, which no test measures.
