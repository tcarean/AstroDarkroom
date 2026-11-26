# 0042. R-055's four cards are promised for the case its test measures

Date: 2026-11-24
Status: accepted 2026-11-24

## Context

R-055 promised four cards in view at the minimum of 720 x 680 "in the worst case the core gives
with cards", and ADR 0029 set that minimum. `R055_AtItsMinimumHeightTheCardsListShowsFourCards`
measured it with the tests' fixture: sizes (100, 80) and (200, 80), 15 keys copied, the 4 `CD`
keys dropped, and the copy written in the tests' temporary folder, a 67-character path on this PC.
On 2026-11-24 the test was found red with a long `%TEMP%`, and the card was measured at the minimum
(96 dpi). The card's lines get 634 px; the two warnings, the drop line and the first closing line,
`Copied 15 keys into <path>.`, take one line each, the annotation reminder two, and the list then
has 89 px, four cards. A line wider than 634 px takes a second line, and the list has 72 px, three
cards. Three of those lines grow with real files:

- the size warning: when all four sizes have four digits, as (6016, 4000) against (5800, 3900), it
  is 636 px in English, two lines, and 580 px in Romanian; with (5601, 3692) against (560, 369) it
  is 622 px, one line;
- the first closing line, which names the file written (the destination, or the new file). Its
  width follows the path's letters (Segoe UI). With the test's 80-character path it is 612 px in
  English and 601 in Romanian, and from 20 keys the Romanian says `de` (`Copiate 35 de chei in`),
  620 px, still one line; a real Siril solve copies 61 or 72 keys (V-001). The paths that grew had
  the form `C:\Users\User\AppData\Local\Temp\r055\<letters>\CopyWcsTests_<random>\dest.fit`:
  with the `<letters>` all `a`, four cards held up to 81 characters and three from 82 to about 130;
  with seven `W` or `M` as the `<letters>`, three at 80; with `i`, four at 90. Other 80-character
  paths with capitals measured 643 to 704 px, two lines. WPF breaks the line before a backslash,
  so a longer path takes a second line, not more, unless a folder's name is long;
- the drop line, which names every key dropped.

So the case R-055 called the worst was the fixture's, not every copy's, and no length of path is a
bound: the line's width is.

## Decision

R-055 promises four cards for the case its test measures, named in full, and says that a line
wider on screen may leave three cards or fewer: the owner's choice of 2026-11-24 ("The tested case
only"), after a first answer that bounded the path's length alone.

## Alternatives rejected

- **A bound on the path's length**, the owner's first answer: the line's width follows the
  letters, and the size warning and the drop line grow with real files too.
- **The English size warning shortened** (`Continuing (--force).`): it would fit with four-digit
  sizes, but only that line, and the console prints it too.
- **The path shown shortened in the middle** (`E:\Photografie\...\stacked.fit`, the whole path in a
  tooltip): the line would no longer show the whole path, and the other lines still grow.
- **A taller minimum.** No height covers every drop line, and a 1920 x 1080 laptop at 150 % has a
  work area of about 680 units, which caps the minimum (R-055).
- **The test left on the real temporary path.** It passed or failed with the PC's `%TEMP%`.

## Consequences

The test runs the real copy and gives the first closing line the case's path through `RunCore`,
so it does not depend on the PC's temporary folder, and asserts the rest of the case: the sizes,
the 15 keys, the 4 keys dropped and the path in the line. R-055 and the test's `MeasuredPath` both
write the path, and change together. At the minimum height, a copy between two sizes of four digits
in English, a wider path, or many keys dropped can leave three cards or fewer; the list scrolls,
and the window can be made taller. The test is red if a font, a margin or a wording makes one of
the case's lines take a second line. The widths were measured at 100 % only; at 125 or 150 %
Display mode rounds the glyphs to the screen's pixels, which no test measures.
