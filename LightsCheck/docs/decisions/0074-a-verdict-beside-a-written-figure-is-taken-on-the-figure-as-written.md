# 0074. A verdict beside a written figure is taken on the figure as written

Date: 2026-11-27
Status: accepted 2026-11-27

## Context

ADR 0067 took the exposure verdict on the shot/read ratio as the row writes it, and left the
other figures written beside a limit to CR-040 of the review of 2026-11-13. They were decided
on the measured value and written rounded, so the word could stand against its own figure:

- a frame's elongation of 1.726 read `1.73` in the table and `elongation 1.73 (from 1.45 the
  frame is marginal)` in its reason, under a row headed `bad (elongation of at least 1.73)`
  and an explanation that says `From 1.73 the frame is bad`, and the frame was marginal;
  1.447 read `1.45` and the frame was good;
- `wide stars: width (FWHM) 3.90 px, over 3.90`;
- `too few stars: 599, under 599`;
- a streak of 2.96 px read `streaks of at most 3.0 px (under 3 px they do not show)`;
- a pattern kept at 1.73 % against a limit of 1.72 % read `the pattern adds up in place:
  1.7 % ... (fine up to 1.7 %)`;
- an RA drift of 1.34 against 1.31 read `1.3"/min; at most 1.3"/min comes from the alignment,
  the rest comes from the tracking`.

## Decision

Where a figure is written beside the limit it is judged against, the verdict is taken on the
figure as it is written: the value and, when it is a figure of the session too, the limit are
written with the decimals the text gives them, read back (`RunReport.Shown`), and compared
(`RunReport.ShownAtLeast`, `RunReport.ShownAbove`). The owner chose it on 2026-11-27 over
writing more decimals at the limit, as on 2026-11-20 for the exposure verdict. It holds for:

- a frame's class by its elongation, the whole star's and the core's, with two decimals,
  against `Th.ElongationBad` and `Th.ElongationMarginal` (R-022, R-090);
- the wide-stars flag: the frame's width and its limit, with two decimals (R-022);
- the stretch whose walking-noise dash shows, with one decimal against
  `Th.WalkingStreakVisible`, and the share of the frames in such stretches, as a percent with
  one decimal against `Th.WalkingSharedFraction` (R-084);
- the pattern that piles in place: what the stack keeps and its limit, as percents with one
  decimal (R-084);
- the RA drift against the alignment's share of it, in arcseconds per minute with one
  decimal (R-050).

The limit of the `too few stars` reason is no rounding matter: a star count is whole, so a
frame is flagged under 599.4 exactly when it is under 600, and the reason writes the limit as
that whole count, the smallest a frame may have and not be flagged. No frame changes there.

Where the limit is a constant (1.73, 1.45, 3 px, 25 %) it moves by at most half of the last
written digit: 0.005 of an elongation, 0.05 px of a streak, 0.05 of a percent. Where the limit
is itself a figure of the session, rounded like the value beside it (the pattern's limit, the
wide stars' limit, the alignment's share of the RA drift), the two can differ by almost one
whole last digit and read alike: with 90 frames and 25 pairs on the same pixels the stack
keeps 1.728 % against a limit of 1.667 %, both written `1.7`, and the pattern does not pile.
Each is far below what the measurement tells apart: the median elongation of two frames of
one session shot back to back differs by more.

## Alternatives rejected

- **The measured value, with one more decimal at the limit** (`elongation 1.726 (from 1.45
  the frame is marginal)`, visibly under the 1.73 from which a frame is bad). It changes no
  class, but it gives one row two formats, and the frame table still shows `1.73` on a
  marginal frame; the owner rejected the same for the exposure verdict (ADR 0067).
- **Rounding with `Math.Round` in the analysis.** The formatter and `Math.Round` do not round
  every binary value alike at a midpoint; reading the written digits back cannot disagree
  with them (ADR 0067).

## Consequences

`SeriesAnalyzer` calls the report's formatter for these comparisons, as it already did for a
trail's angle (R-092): the decimals a figure is written with are now part of its rule, and a
text that writes one of these figures with other decimals must change the rule's too. The
thresholds of `Thresholds.cs` are as they were. Figures decided in the report and not in the
analysis stay CR-057 of the review.

The CSV of R-028 writes each measurement with every digit (`SeriesOutputs.Csv`), so a row of
it can read an elongation of 1.726 beside the class `BAD` and the reason `elongation 1.73
(from 1.73 the frame is bad)`, or a width of 3.904 and no wide-stars reason, the limit, 3.90
as the report writes it, being in no column. The file holds the measurement, the class is
taken on what the report writes; nothing is rounded in the file.
