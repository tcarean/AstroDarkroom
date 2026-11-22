# 0117. The word beside a figure follows the figure as printed, the verdict the exact value

Date: 2026-11-22
Status: accepted 2026-11-22

## Context

A report prints a figure rounded and, beside it, a word that compares it with a threshold or an
edge. The word was chosen on the exact value, so at a boundary the two disagreed. The review of
2026-11-13 (CR-025) listed three places; the failing tests of 2026-11-22 showed the lines:

| Value | The line printed |
|-------|------------------|
| error of the mean 2.003 | `2.00 points   <- above the threshold of 2.00` |
| centre at 49.96 % | `at 50.0 %, 0.0 points below the target 50-65 %` |
| corner at 1.0004 x the calibration corner | `your corner is at 1.00 x the corner the profile was measured on: a little beyond what was measured` |

ADR 0092 (a difference that rounds to zero is written `+0.00`, and the word about its sign
follows the digits) and ADR 0114 (a correction is printed only when it shows as a tenth or
more) had already taken the same side for two other texts.

## Decision

The owner's choice of 2026-11-22, between "only the words follow the figure as printed" and "the
verdict is taken on the figure as printed":

1. A verdict and a condition stay on the exact value, with the scale's strict `<`. No verdict
   changes.
2. The word beside a figure is chosen on the digits printed. A figure that prints as its
   threshold is `at the threshold`, and the series reason says the error `is as large as` the
   OK threshold (`Numbers.ShowTheSame`). A distance that prints as `0.0 points` is `just below`
   or `just above` the target, with no figure (`Numbers.RoundsToZero`). A corner that prints as
   `1.00 x` the calibration corner gets no sentence, as one that coincides.
3. The same holds for the sky correlation on either side (`0.70`, `-0.70`).

## Alternatives rejected

- **Take the verdict on the figure as printed** (49.96 % prints as 50.0 % and would be inside
  the target). It changes formulas in `Analysis/`, and the same question then opens at every
  threshold of the tool: the residual scale, the depth scale, the five tests. For the error of
  the mean the word would still be needed, since the threshold itself fails.
- **Print more decimals at a boundary** (`49.96 %, 0.04 points below`). The reader would see a
  figure change its precision from one run to the next, and 0.04 points of exposure mean
  nothing.

## Consequences

- R-032, R-043 and R-072 hold the rule; `R032_AnErrorThatPrintsAsItsThresholdIsAtItNotAboveIt`
  and `R032_ACorrelationThatPrintsAsItsThresholdIsAtIt` in `LightSeriesReportTests`,
  `R043_ACentreThatPrintsAsTheTargetsEdgeIsJustOutsideIt` in `ExposureReportTests` and
  `R072_ACornerThatPrintsAsTheCalibrationCornerGetsNoExtrapolationSentence` in
  `LensProfileTests` read the lines at the boundary and one step away from it.
- A figure that passes while printing as its threshold (an error of 1.997, `2.00 points` with
  no mark) is left as it is: nothing beside it says "above".
- The verdict scales printed under a verdict are not worded this way: a depth difference of
  0.0296 stops prints `+0.03` and `PERFECT` under `under 0.03 stops PERFECT`. The review did not
  list them; a task that takes them would word every scale the same way.
- No golden changes: the goldens' figures are far from their thresholds.
