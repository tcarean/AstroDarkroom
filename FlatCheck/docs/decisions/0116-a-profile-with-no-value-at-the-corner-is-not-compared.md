# 0116. A profile with no value at the master's corner is not compared and gives no verdict

Date: 2026-11-22
Status: accepted 2026-11-22

## Context

The sixth structure test compares the master's depth at the corner with the depth of the lens
profile's model there (R-016), `log2(centre / corner)` of the model's raster. A profile's model is
a polynomial fitted up to the corner of the sensor it was measured on; beyond that corner it
extrapolates, and it can fall to zero or below (`VignettingModel.CalibrationCornerRadius` says
so). The depth is then NaN or infinite, and so is the difference. `Stats.DepthVerdict` puts NaN on
the worst band, which is the residual scale's rule for a master that cannot be measured (ADR
0015).

The review of 2026-11-13 (CR-024) listed the texts as "to measure". Measured on 2026-11-22 with
the console built from `main`, on the real master `Nikkor 35mm DX/ISO400/f2.8-sky`, with `--lens
"tokina 11-20" --source lensfun --focal 20 --fstop 2.8 --crop 1.0`: both shipped lensfun entries
were measured on APS-C (crop 1.534 and 1.61), the full-frame corner lies at 1.53 and 1.61 times
theirs, and the report printed

```
profile 20 mm, f/2.8, infinity : NaN stops (corner = NaN % of centre)   difference NaN stops = NaN % [REDO]  <- the nearest, gives the verdict
VERDICT: REDO
  shape     : GOOD - the five tests
  depth     : REDO - by NaN stops against the lensfun Tokina AF 11-20mm f/2.8 AT-X Pro DX ... profile
  The master darkens toward the corner LESS than the lens profile says: ...
```

with exit code 3. So the defect is a wrong verdict, not only wrong words: the master is told to
be redone because the reference cannot be read.

## Decision

The owner's choice of 2026-11-22, between "no verdict from such a profile" and "the verdict stays
REDO and only the words change":

1. A row whose model has no finite depth at the corner cannot be read (`ProfileDepth.Readable`,
   asked of the profile's depth, so that a master whose own depth is not a number is not taken
   for a profile that cannot be read: its difference is NaN too, and still reads `REFA`). It has
   no verdict of its own (`Stats.NotApplicable`), never gives the comparison's verdict, and is
   left out of the spread between the profiles and of the count the summary prints.
2. Its row is shown, with words where the figures would be: `no usable value at your corner -
   not compared`.
3. When rows were made and none can be read, nothing was compared: the gap
   `ComparisonGap.NoReadableProfile`, set by `VignettingComparison` itself. The run's verdict and
   exit code are the five tests', as for every other gap (R-017), and the reason names the lens
   and how far the corner lies beyond the one the profile was measured on.
4. `Stats.DepthVerdict(NaN)` stays `REFA`: `--against` reads a master's own figure through it.

## Alternatives rejected

- **Keep REDO and change the words.** "What cannot be computed falls on the bad side" protects
  against a master that cannot be measured. Here the master was measured and the reference was
  not; redoing the flats would change nothing.
- **Refuse a profile whose corner lies beyond its calibration corner at all.** A small
  extrapolation is the ordinary case (a D3300 on a profile measured at crop 1.61 sits at 1.06) and
  reads well; the report already warns from 1.1 up.
- **Clamp the model at a small positive value.** It would print a depth of many stops and a
  verdict from a number the profile never held.

## Consequences

- R-016 and R-017 hold the rule. `R016_AProfileWithNoValueAtTheCornerIsNotComparedAndGivesNoVerdict`
  and `R016_ARowThatCannotBeReadNeverDecidesAndStaysOutOfTheSpread` in `VignettingComparisonTests`,
  `R017_AProfileWithNoValueAtTheCornerIsSaidSo_NotAsRedo` and
  `R016_ARowWithNoValueAtTheCornerSaysSoAndTheOtherRowDecides` in `StructureReportTests`,
  `R093_SplitRun_AProfileWithNoValueAtTheCornerGetsDashesNotNaN` in `SplitRunTests`, and the
  golden `structure_profile_unreadable` (with its English twin) pin it.
- A model that is still positive at the corner but far beyond its calibration corner gives a
  finite depth that means little. That is not this decision's: the row carries the warning `FAR
  beyond what was measured, there the profile cannot be trusted`, and its verdict stands as before.
- The window composes no text of its own: the Structure tab shows the gap's text or the row's
  words as the core gives them, with the grey `NOT APPLICABLE` chip of the row's verdict, and the
  Split table a dash in the cells of such a row. One line of the window changed:
  `LensProfileRow.DiffAndError` shows the difference's words alone when the row has no error.
