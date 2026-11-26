# 0125. A given parameter is printed with the decimals it was given

Date: 2026-11-22
Status: accepted 2026-11-22

## Context

The console and the window take the viewing distance, the widths, the passepartout and the
frame as numbers with decimals, and the figures are computed on them as given. The report
printed the distance with one decimal and the three lengths with none (CR-025 of the code
review of 2026-11-13):

- `--distance 1.25` read `Viewing distance: 1.3 m`, and without stars the evidence gave
  `the threshold is 70 dpi = 25.4 / (0.29 mm/m x 1.3 m)`, a formula that gives 67;
- `--sizes 59.4,84.1` gave the rows `59` and `84`, `--sizes 60.2,60.4` two rows `60`, and
  `--sizes 100.4` a row `100  (over the limit)`;
- `--passepartout 7.5 --frame 2.5` read `passepartout 8 cm, frame 3 cm` in Appendix F, "every
  parameter as used";
- the refusal of a narrow passepartout printed both with one decimal, so `--passepartout 5.95
  --frame 3` read "the passepartout (6.0 cm) is under twice the width of the frame (3.0 cm)".

`Fmt.Dmax` was written against the same defect for the Dmax (R-101).

## Decision

A value the user gave is printed with the decimals it was given, wherever the report, a
recommendation or a refusal shows it. Two formatters in `Report/Fmt.cs`:

- `Fmt.Given`, for a width, the passepartout and the frame: every decimal given, no trailing
  zero (`60`, `59.4`, `7.5`);
- `Fmt.Given1`, for the given viewing distance and for the lengths of the passepartout's
  refusal: the same, never without a decimal (`2.0`, `1.5`, `1.25`), as those texts always
  wrote them.

Both write up to fifteen significant digits and never an exponent (the formats
`0.###############` and `0.0##############`), which gives back what was typed, without its
trailing zeros, for any value typed with at most fifteen digits and fifteen decimals; past
either, the rest is rounded away (`--distance 1e-16` reads `0.0 m`). The platform's own
conversion of a double was the first choice and gives the
same text for an ordinary value, but writes `1E-05` for 0.00001 and `1E+15` for a width no list
holds; the review of the branch found it. A figure the tool computes keeps
its rounding: the height, the outer size, the dpi. The size table's distance column keeps its
two decimals on every row, given or computed; a distance typed with three is whole in the
header, in the recommendation and in Appendix F.

With whole centimetres and a distance of one decimal the output is what it was, so no golden
moves.

## Alternatives rejected

- **A fixed number of decimals** (two for centimetres, as `Fmt.Dmax` has): a third decimal
  would be rounded again, the defect one step further.
- **The text as typed**, kept beside the number: `1,5` and `1.50` would print as typed, and the
  window and the console would each need to carry the text through `Parameters`.

## Consequences

- The size table's width column stays six characters wide: a width written with more than six
  characters (`100.125`, `59.4051`) pushes the rest of its row right by the extra ones, in the
  report and in the Rezolutie tab, which shows the same rows.
- Guards: `R101_AGivenLengthOrDistanceIsPrintedWithItsDecimals`,
  `R101_TheSizeRecommendationNamesTheWidthAndTheDistanceAsGiven`,
  `R101_TheNarrowPassepartoutRefusalShowsTheValuesAsGiven`.
