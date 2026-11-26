# 0070. A single-precision figure of libraw is taken by its shortest decimal

Date: 2026-11-26
Status: accepted 2026-11-26

## Context

libraw keeps a raw's shutter, aperture, focal length and ISO in single precision, and
`RawReader.FillShootingInfo` assigned them to the frame's `double?` fields as they are. A plain
widening keeps the single's own binary digits: 120.2 s, which a single cannot hold exactly,
became the double 120.19999694824219. The console and the window round every figure and hid
it; the CSV writes every digit a number needs to be read back. The review of 2026-11-13 listed
it as CR-028, evidence `to measure`. Measured on 2026-11-26 with `--out` on three lights of the
Veil session of 2026-10-06 (Nikon D3300, 120.2 s, f/2.8): `exposure_s` read
`120.19999694824219`, `fnumber` `2.799999952316284`, and `pause_s` `22.8000031`, where the
frames' times give 22.8 (the pause is the time between two frames less the exposure).

## Decision

Each of the four figures is taken as the shortest decimal number that gives the same
single-precision value, read as a double (`RawReader.Widen`: the single formatted with .NET's
round-trip format, which since .NET Core 3.0 writes the shortest such decimal, then parsed).
The camera wrote a short decimal fraction (EXIF holds 1202 over 10), libraw rounded it to the
nearest single, and the shortest decimal of that single is the number the camera wrote
whenever it had seven significant digits or fewer, which an exposure, an f-number, a focal
length and an ISO always have. A whole number, 135 mm or ISO 1600, is unchanged.

The correction is made where the figure enters, in the reader, not where it is written: the
pause, the total exposure and the span are worked out from the exposure, and come clean with
it. The CSV keeps writing every digit of a number; nothing is rounded there.

The lens block of `FillShootingInfo` (the lens's range and its maximum aperture) is FlatCheck's
hunk and stays as it is: those figures are only ever written rounded, in the inventory's lens
line.

## Alternatives rejected

- **Rounding in the CSV** (a fixed number of decimals for `exposure_s`, `fnumber`, `pause_s`).
  It hides the digits in one file and leaves the wrong number in every sum; and a count of
  decimals that suits 120.2 s cuts 1/4000 s.
- **Rounding the single to a fixed number of decimals in the reader.** The same: no count
  suits both 120.2 and 0.00025.
- **Reading the EXIF fractions ourselves.** The raws are read through libraw alone (ADR 0003);
  a second parser for four numbers is not worth its risk.

## Consequences

- A raw session's CSV reads `120.2`, `2.8`, `22.8`. The exposure moves by 0.000003 s, so the
  total exposure of the Veil session's 87 frames moves by 0.0003 s: no figure the reports
  write changes, and every recorded validation figure stays inside its tolerance.
- `RawReaderTests` holds the conversion (`R003_ASinglePrecisionFigureIsTakenByItsShortestDecimal`)
  and a decode of a generated DNG that carries 1202/10 s and f/28/10
  (`R003_ARawsExposureAndFNumberComeBackAsTheCameraWroteThem`).
- FlatCheck's reader, from which these assignments came, was not looked at.
