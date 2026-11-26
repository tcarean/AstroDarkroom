# 0071. A level on a scale from 0 to 1 is written with five decimals

Date: 2026-11-26
Status: accepted 2026-11-26

## Context

A FITS without an integer `BITPIX` is read on the scale 0..1 (R-017), as Siril writes a
calibrated light. The reports wrote every level in ADU with no decimal and every noise with
one, which suits the counts of a camera and reads `0` and `0.0` for every figure of such a
frame: `R 0 (saturated 0, min 0)`, `median 0, centre 0, corners 0 .. 0`, a `bg` column of
zeros, `0 -> 0 ADU on green`. The measurement was right and the text showed nothing of it; the
review of 2026-11-13 listed it as CR-030. The scales a frame can have are a raw's (libraw's
white and black), 255, 65535 and 4294967295 for a FITS of 8, 16 and 32 bits, and 1 for a float
one (`FrameRun.AssumedScale`).

## Decision

A level is written with five decimals when its frame's scale, white less black, is shorter
than 10 ADU, and with none otherwise; a noise with one decimal more than a level, six and one
(`RunReport.LevelDecimals`, R-101). The owner approved the rule with the plan of 2026-11-26
(`docs/plans/2026-11-26-fix-cr-027-to-cr-031.md`), shown beside the other way below.

Five, because 0.00001 is about one step of a 16-bit file spread over 0..1 (1/65535 =
0.000015): the decimals a level of such a frame can carry. The limit of 10 ADU stands far from
both kinds of scale, 1 and 255 at the least, so no frame is near it.

A frame's own cells (`--frame`, the `bg` column) follow that frame's scale; the rows that
speak of the whole session follow the scale of the first frame that was measured, since the
frames of a session share their scale.

## Alternatives rejected

- **Multiplying a 0..1 frame by 65535 for display.** The figures would no longer be the
  file's own, the `scale 0 .. 1 ADU` line would contradict them, and the CSV, which keeps the
  file's values, would disagree with the report.
- **Decimals worked out from each figure** (three significant digits). Two cells of one column
  would then have different decimals, and a column of levels would not line up.
- **Decimals by a continuous rule of the scale's length.** It would give a 12-bit raw two
  decimals and change every report of a camera, for figures that are whole counts.

## Consequences

- Nothing changes for a raw or an integer FITS: the golden texts are as they were.
- The rule reads the scale, not the pixels. A float FITS whose pixels are not on 0..1 (some
  programs write 0..65535 in float) is read on 0..1 all the same (R-017, older than this
  decision), so whatever is judged against the scale is already off for it; its levels,
  which read `2000`, now read `2000.12345`. Not handled: telling such a file apart is a reading of the data, which
  `FrameRun.AssumedScale` does not do. In the window the `bg` cell of such a frame, and of a
  frame whose level is under zero (`-0.00012`), is longer than its column: it is cut with an
  ellipsis and has its text as a tooltip.
- The read noise is written with the lights' decimals also when the biases are on another
  scale than the lights (float lights with raw biases): a session whose ratios mean nothing
  anyway, not handled.
- `LevelDecimalsTests` holds the rule, the frame block and the series rows of a float session,
  which `SessionFixture.WithStarSeries(floatScale: true)` writes.
