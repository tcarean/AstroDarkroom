# 0118. A synthetic flat with a value at or below zero is not written

Date: 2026-11-22
Status: accepted 2026-11-22

## Context

`--synthetic` writes the lens profile's model as a flat: `V = 1 + k1 r^2 + k2 r^4 + k3 r^6` at
every pixel (R-071, R-072). The polynomial is fitted up to the corner of the sensor the profile
was measured on. Beyond it the polynomial extrapolates and can fall below zero, and the value
was written as it came. The task that closed the review's CR-024 met it and listed it as CR-061.

Measured on 2026-11-22 on the real master `Nikkor 35mm DX/ISO400/f2.8-sky` (6016 x 4016), with
the shipped lensfun `Tokina AT-X 11-20 F2.8 PRO DX Aspherical` (measured on crop 1.61) and
`--crop 1.0`: the report printed `corner (the 5 % box) : NaN % of the axis (NaN stops)` under the
warning `FAR beyond what was measured`, the flat was written and the exit code was 0. Read back,
the file held 1,439,728 pixels at or below zero of 24,160,256 (5.96 %), from 0.85 of the way
from the centre to the corner outwards, the lowest -1.01.

The owner asked whether that combination is valid at all. For that lens it is not: a DX lens on a
full-frame sensor is a slip of `--crop`, or a DX lens forced to the whole sensor, whose corners
are black. Counted in the shipped lensfun database the same day, the valid ways in are:

- a full-frame lens whose only profile was measured on an APS-C body, on a full-frame camera: 35
  lenses by a strict filter on the name (Sigma 24mm F1.4 DG HSM Art on 1.534, Canon EF 50mm
  f/1.8 on 1.613, Tamron SP 70-300mm Di USD on 1.534), and 13,040 of the 29,594 vignetting
  entries (44 %) reach zero by 1.61 times their own corner;
- a corner a little beyond the profile's own, as a profile measured on Canon's APS-C (1.61) has
  on a Nikon or Sony APS-C sensor (1.52), a corner at 1.06: 427 entries of every crop (1.4 %)
  reach zero by 1.06 times their own corner, 16 of them measured on Canon's APS-C;
- a profile that reaches zero inside the sensor it was measured on: 134 entries (0.5 %) of 17
  lenses. The owner chose on the description "circular fisheyes"; the branch's second review
  counted them on 2026-11-26, and 35 entries are two circular fisheyes' (Sigma 8mm f/3.5 EX DG
  Circular, Canon EF 8-15mm f/4L Fisheye, zero from 0.63 of the radius) while 99 are fifteen
  ordinary lenses' and compacts' whose polynomial touches zero in the last 2 % of the radius
  (Canon RF 24-240mm, RF 24-50mm, RF 24mm F1.4, Sony E 16-55mm f/2.8 G, E 18-135mm, the
  PowerShot G1X, G7 X and SX families; one, the G1X Mark II, from 0.90). The corrected count
  went back to the owner, who kept the refusal for them too (2026-11-26).

## Decision

The owner's choice of 2026-11-22, between refusing to write, writing with a plain statement, and
refusing only beyond the profile's own corner:

1. When the model gives zero or less, or a value that is not a finite number, at any pixel of the
   frame, no flat is written. `SyntheticFlatBuilder.Build` counts those pixels
   (`SyntheticFlatResult.NonPositiveShare`) and `SyntheticRun.Execute` refuses on any.
2. It is an input refusal like the others of R-071: exit 1 in the console, the refusal card on
   the Sintetic tab, no report of the flat.
3. The refusal says on what share of the frame, then the cause, by where the zero first
   appears (`SyntheticFlatResult.FirstNonPositive`). Beyond the corner the profile was measured
   on: how far the frame's corner lies beyond it, and the remedy (a profile measured on that
   format, or a checked `--crop`). At or inside it: that the profile says the lens does not
   light that part of the frame, wherever the frame's corner falls. A share that would print as
   `0.0 %` is `less than 0.1 %`, and a corner that would print as `1.00 x` is not said to lie
   beyond (ADR 0117).

## Alternatives rejected

- **Write it and say so plainly.** The file would stay on the disk under the master's name
  pattern; a light divided by it comes out with corners of the wrong sign, or infinite, and
  nothing in Siril says why.
- **Refuse only beyond the profile's own corner, write a circular fisheye's flat.** Two rules for
  one fact: below zero the polynomial is not a brightness in either case, and a flat of zero in
  the corners divides by zero there.
- **Clamp the values at a small positive number.** It writes a figure the profile never held, and
  the corners of the calibrated light would be multiplied by its inverse.
- **Refuse every large extrapolation** (above 1.1, where the report already warns). A profile
  that stays positive there is still the best the databases have for that sensor; the warning
  stands.

## Consequences

- R-071 holds the rule. `R071_AProfileAtOrBelowZeroOnTheFrameIsRefused_BeyondItsOwnCorner`,
  `R071_AProfileAtOrBelowZeroInsideItsOwnCornerIsRefused_AsALensThatDoesNotLightIt` and
  `R071_AFewPixelsAtZeroAreEnoughToRefuse_AndAShareThatPrintsAsZeroIsSaidAsLessThan` in
  `LensProfileTests.cs`, the golden `synthetic_below_zero` with its English twin, and
  `R071_AProfileBelowZeroOnTheFrameIsRefusedOnTheTab_AndNothingIsWritten` in `SyntheticTabTests`
  pin it.
- A circular fisheye gets no synthetic flat at all on the format it was measured on. Neither
  do the fifteen ordinary lenses above at the settings whose profile touches zero, for a
  handful of corner pixels: a Canon RF 24-240mm at 24 mm on its own full-frame body is refused
  with `less than 0.1 % of your frame`. The owner's choice of 2026-11-26: one pixel at or below
  zero spoils the calibrated light there, and a value put in its place would be one the
  profile never held.
- The sentence about the corner lying beyond says what the model's geometry says, and that
  geometry takes the frame's long side as `36 / crop` whatever its shape, which puts a 4:3
  sensor's corner at 1.04 times its own profile's (the review's CR-062, open).
- The structure comparison builds the same raster and is not refused by this: it asks only
  whether the corner has a depth (ADR 0116), and a profile below zero somewhere else on the frame
  still gives a row.
- The depth table no longer prints `NaN` for such a profile: a flat that is reported is above
  zero at every pixel.
