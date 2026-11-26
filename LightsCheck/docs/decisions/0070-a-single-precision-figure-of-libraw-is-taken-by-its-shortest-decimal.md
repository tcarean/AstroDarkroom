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
EXIF holds a fraction (1202 over 10 for 120.2 s) and libraw rounds it to the nearest single.
When the fraction is a decimal of six significant digits or fewer, as 120.2 s, f/2.8 and
16.7 mm are, the shortest decimal of that single is that number again: a single keeps six
decimal digits whole. A whole number, 135 mm or ISO 1600, is unchanged. A fraction that is no
short decimal, 1/3 s, comes back as the single's shortest decimal, 0.33333334: a tidier
number than the plain widening gave, and still not the camera's third.

The correction is made where the figure enters, in the reader, not where it is written: the
pause, the total exposure and the span are worked out from the exposure. The CSV keeps
writing every digit of a number; nothing is rounded there.

The pause needed one thing more, found by the review of the branch. The end of an exposure
was the start plus the exposure by `DateTime.AddSeconds`, which cuts the fraction of a second
to whole ticks of 100 ns; the double nearest 133.2 lies a hair under it, so the end fell one
tick early and the pause after such a frame read `16.8000001`. 120.2 lies a hair above and
was right. `CadenceAnalyzer` now rounds the exposure to the nearest tick (R-006).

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
  total exposure of the Veil session's 87 frames moves by 0.0003 s, far under what any report
  writes; on the three raws the console's text was the same line for line. The validation
  runs on the recorded sessions, before and after the cadence's change, are in the task's plan,
  `docs/plans/2026-11-26-fix-cr-027-to-cr-031.md`.
- `RawReaderTests` holds the conversion (`R003_ASinglePrecisionFigureIsTakenByItsShortestDecimal`),
  a decode of a generated DNG that carries 1202/10 s, f/28/10 and 167/10 mm
  (`R003_ARawsExposureAndFNumberComeBackAsTheCameraWroteThem`) and one of 1/3 s; the ISO, a
  whole number on the raws read here (1600 and 400, a Nikon D3300's), has no decode test. `SessionFolderTests` holds the pause
  (`R006_APauseAfterADecimalExposureCarriesNoStrayDigit`).
- FlatCheck's reader, from which these assignments came, was not looked at.
