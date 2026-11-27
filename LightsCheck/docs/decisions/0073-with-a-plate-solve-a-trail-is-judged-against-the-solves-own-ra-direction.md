# 0073. With a plate solve, a trail is judged against the solve's own RA direction

Date: 2026-11-26
Status: accepted 2026-11-26
Supersedes: 0011 in part (the direction a trail is compared with, when there is a plate solve)

## Context

A frame flagged for trailing says which mount axis its trail runs along: `trail on RA`, `on
DEC` or `oblique` (R-033), and the `trail direction` row says the same of the session's mean
angle. The rule compared the trail's angle with the image axis nearest to RA, within
`Th.TrailAxisTolerance` (25 degrees): `Wcs.RaAxis` reduces the plate solve to `X` or `Y`, though
the solve read a moment before holds the true direction of RA in the image. With the camera
turned 25 to 65 degrees from RA a trail along RA could not read `on RA`: on a solve turned by 35 degrees a
frame trailed exactly along RA has a trail at 35 degrees, 35 from one image axis and 55 from
the other, and read `oblique`, the word for a knock or for both axes at once. The review of
2026-11-13 (CR-036, `owner`: R-025 and R-033 stated the rule on the image's axes and the code
followed them).

Measured on 2026-11-26, on the two recorded sessions that have a plate solve: the stack of
`Veil/2026-10-06-3h` puts RA 0.23 degrees from the image's Y axis and that of `Veil/2026-11-06`
0.39 degrees (the camera is mounted square to the axes on this setup; the Smida stack is not
solved). The trails recorded there (V-009) lie 73 to 90 degrees from X, at most 17 degrees from
Y, so no frame is within half a degree of the 25 degree limit and no word changes on them.

## Decision

The owner's answer of 2026-11-26, the recommended one: with a plate solve, a trail is judged
against the direction RA runs along in the lights as the solve gives it, with the same 25
degrees; without a plate solve, as before.

- `Wcs.RaDirectionDeg` is that direction: the one along which DEC does not change, in the
  lights' own pixels (the raws' reversed rows included, as for the mount's moves, ADR 0013 and
  ADR 0023), in degrees from the image's x axis with y down, the convention of a frame's trail
  angle.
- `SeriesAnalyzer.TrailAxisOf` takes a direction instead of an image axis: `on RA` within
  `Th.TrailAxisTolerance` of it, `on DEC` within the same of the direction across it, `oblique`
  otherwise. Without a plate solve the direction is the image axis the trails gave (R-025), 0
  or 90 degrees, which is the old rule unchanged.

## Alternatives rejected

- **The rule left on the image axes, the entry rejected.** Right for a camera mounted square,
  and wrong in words for any other: the report would call a tracking trail a knock.
- **The tolerance widened.** At 45 degrees it would call every trail `on RA` or `on DEC` and
  none oblique, on every session.
- **The direction of DEC read from the solve too, instead of the perpendicular to RA.** On a
  solve the two differ only by the skew of the matrix, far under the tolerance; one direction
  keeps `on RA` and `on DEC` from overlapping or leaving a gap.

## Consequences

- A session shot with the camera turned reads `trail on RA` where the trails follow RA.
- No word changes on the recorded sessions (measured above; `/validate` holds V-009 and V-014).
- `RaAxis`, the image axis nearest to RA, still names the axis in the `RA axis` text of the
  `trail direction` row and labels the drift and the dithering (`X = DEC`, `Y = RA`). With the
  camera turned far from the axes those labels are rough; the review list has it as CR-068.
- R-025 and R-033 say the new rule; ADR 0011, which introduced the per-frame axis word, stated
  it on the image axis and keeps the rest of what it decided.
