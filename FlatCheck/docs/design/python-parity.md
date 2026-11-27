# The frozen Python prototype and the parity goldens

> Moved from CLAUDE.md on 2026-09-25 (ADR 0001), rewritten on 2026-09-26 when the cross-check
> was retired (ADR 0047), then cut on 2026-09-27 to what neither CLAUDE.md nor a decision record
> says (ADR 0051): the retirement and its last result are ADR 0047, the divergences ADR 0038,
> the `FitCenter` guard ADR 0014. **Covers:** in full, `FlatCheck.Tests/ParityGoldenTests.cs`,
> `ParityFixtures.cs`, `CrossCheckFixtures.cs` and the coverage of `Golden/parity_*.txt`; by
> pointer, `flatcheck.py` and `crosscheck.py` (frozen at 2.2.0) and the intentional divergences
> of the frozen file. A change to the code this describes means this note is updated in the
> same task, or deleted with the decision it explains.

## What the cross-check was

ADR 0047 (and the superseded ADR 0005 and ADR 0038) hold it: `flatcheck.py` as the numeric
oracle, `crosscheck.py` over 43 scenarios comparing the full text and every numeric token (as
floats, tolerance 1e-9), the check outside the gate because it needed a second toolchain, and
its last run on 2026-09-26 (26 byte-identical, 16 text-only, 1 known divergence, 0 numeric
differences).

## What replaced it

ADR 0047 holds the decision (the two files frozen at 2.2.0 and unmaintained, the 43 scenarios
as golden files carrying the oracle's last word, a re-approval there as a C#-only call, the rule now named "Formula changes re-validate"
pointed at `/validate`); CLAUDE.md "Layout" says the same in one line. The mechanics:

- `ParityFixtures.WriteAll` writes the same synthetic FITS the cross-check used, with the same
  names.
- `ParityGoldenTests` holds the scenario table, name and arguments exactly as `SCENARIOS` in
  `crosscheck.py` had them, runs the console in-process over each one through
  `GoldenOutputTests.RunCli` (same scrubbing of paths and banner) and compares with
  `Golden/parity_<slug>.txt`, where the slug is the scenario name lower-cased with every run of
  non-alphanumerics turned into `_` (`expo 25% --sky` is `parity_expo_25_sky.txt`). The exit
  code is the last line of each file, `[exit N]`.
- `CrossCheckFixtures.DumpsFixturesWhenAsked` still dumps the fixtures to the folder named by
  `FLATCHECK_DUMP_FIXTURES`, so `python crosscheck.py <folder>` can be run by hand against the
  frozen prototype for as long as its output means anything. Nothing requires it.

## Coverage of the 39 scenarios

(A 40th row, `structure odd raster 526x518`, was added on 2026-11-13 for the sector boundaries
of an odd raster, ADR 0107. It is not one of the cross-check's: nothing confirmed its figures,
it is a snapshot judged like any golden, and with two decimals printed it shows that the new
branch runs rather than pins the rule, which `R131_*` in `MetricsTests` does. A 41st, `light
nan patch`, was added on 2026-11-27 for the tiles without a value that the background fit
leaves out, R-030 and the review's CR-031: a snapshot too. What confirms it: its radial
figure, `+45.57 %`, is the one of `light undercorrected`, the same scene without the patch,
and `R030_ATileWithoutAValueIsLeftOutOfTheFit` in `LightAnalyzerTests` pins the rule. The
prototype would have refused that file, as the C# did until then.)

Kept whole on purpose (ADR 0047), 43 until the four `--ratio` scenarios left with the mode on
2026-10-26 (ADR 0067): 15 structure, 11 `--light` (three of them series folders), 13 `--expo`.
Across them: all four residual bands (`grad_bun`, `grad`,
`grad_refa`, plus the clean field), both gradient directions and a diagonal, an inverted
(over-corrected) field, a pure sky plane, a constant frame, mild and heavy vignetting, an offset
pedestal, nebulosity in one quadrant, a dust shadow (the local-spot line and its position),
768x512 and 512x768 frames, BITPIX 16, 32 and -32, a float master divided by 65535 as Siril
writes it (the levels line that used to print `0 / 0`), a CFA frame with `BAYERPAT` and the same
with `ROWORDER = 'BOTTOM-UP'` (the phase moves by one row on an even height), the exposure bands
either side of each boundary with and without `--sky`, a 12-bit frame with `--sat` and
`--black`, the `--light` field-of-view refusal and its `--fov` override, and a series with
`--pattern`. The ~11 that share their bytes with a golden in `GoldenOutputTests` printed the
same numbers on 2026-09-26, which was the sanity check of the capture.

## Intentional divergences of the frozen file

ADR 0038 lists them (no 4-panel figure, no `suggest_shutter`, `Percentile` on an empty list,
`libraw` against `rawpy` in two lines, no console histograms, `--sat=4095` against
`--sat=4095.0`, the capitalised `--light` diagnosis, and the modes that exist only in C#);
ADR 0047 and CLAUDE.md ("Layout") make the prototype prior art, not a reference, so nothing is
"fixed" on either side. ADR 0014 and ADR 0038 hold the first numeric divergence (the second,
the whole rings' median, is the 2026-11-06 bullet below): on a perfectly
constant frame the C# guard `|det| < 1e-15` in `FitCenter` prints `nedeterminat` where Python
placed the illumination peak at (136, 136) with a 6.35 % offset; the C# is the correct one and
stays (pinned by `FitCenter_OnAConstantImage_FallsBackToTheGeometricCentre` and
`parity_structure_uniform.txt`). Two facts the ADRs do not spell out:

- Structure with `--raw` / `--lens` exists only in C#; without the two flags the output is
  identical, which the 15 structure scenarios pin.
- The capitalised diagnosis ("Fondul CADE/CRESTE spre margini") accounted for the wording-only
  differences in the `--light` scenarios that print one, until 2026-11-01; the sign *is* the
  diagnosis, so the emphasis was deliberate.
- On 2026-11-01 every `--light` sentence the console shares with the window's End to end tab was
  rewritten in plain words (ADR 0082, R-105): the three diagnoses, the two undetermined reasons
  and the closing paragraph of an undetermined series, the wide-field refusal, the warning at
  the limit. The eleven `parity_light_*.txt` were recaptured, with the owner's yes, for those
  text lines alone (the two diagnosis lines in nine of them, seven in the too-wide refusal, eleven
  in the sweeping series); every figure is unchanged. A C#-only call, like the rest.
- The second map of `--ratio` was named `-world.png` from 2026-10-25 (ADR 0062; Python wrote
  `-lume.png`): the four `parity_ratio_*.txt` were recaptured, with the owner's yes, for that
  one line each, the map's path; every figure was unchanged. A C#-only call, like the rest.
- The `--ratio` mode was removed on 2026-10-26 (ADR 0067): the four `parity_ratio_*.txt` were
  deleted, and the 17 parity goldens whose text recommended `--ratio` as the next test (the 15
  structure scenarios, `parity_light_too_wide_field`, `parity_light_series_sweeping`) were
  recaptured, with the owner's yes, for those sentences alone: the "why the residual matters"
  paragraph (one line in every structure scenario), the REFA advice (two lines, in
  `parity_structure_band_refa`), the too-wide refusal and the series' closing paragraph (two
  lines each). Every figure is unchanged. A C#-only call, like the rest.
- The note under the illumination offset said, until 2026-10-26, that past a threshold the offset
  "cade inapoi spre 0", which is what it did before the vertex guard of ADR 0014; since that guard
  the row reads `nedeterminat` once the peak leaves the frame, and the note said so ("iar cand
  varful iese din cadru e nedeterminat", R-013) until its plain-words rewording of 2026-11-01
  (below). The 15 `parity_structure_*.txt` were recaptured,
  with the owner's yes, for that one line each; every figure is unchanged. A C#-only call, like
  the rest.
- On 2026-11-01 the structure sentences the console shares with the window's Structure tab were
  rewritten in plain words too (ADR 0083, R-122): the scale's meanings, the paragraph on why the
  residual matters, the illumination-offset explanation and its undetermined row, the local-spot
  note and warning, the advices. The 15 `parity_structure_*.txt` were recaptured, with the
  owner's yes, for those text lines alone (17 to 21 lines each); every figure is unchanged. A
  C#-only call, like the rest.
- On 2026-11-01 the exposure sentences the console shares with the window's Exposure tab were
  rewritten in plain words too (ADR 0084, R-123): the too-low advice ("Sub ~30 % in centru") and the
  refusal of a processed file. `parity_expo_25`, `parity_expo_25_sky`, `parity_expo_30` and
  `parity_expo_debayered` were recaptured, with the owner's yes, for one or two text lines each;
  every figure is unchanged. A C#-only call, like the rest.
- On 2026-11-06 the even-harmonic correction of the radial model was extended to the whole
  rings (R-014, ADR 0091): a figure changed, for the first time since the freeze. The residual
  after the radial model moved by 0.01 on four structure scenarios, one line each:
  `parity_structure_clean` and `parity_structure_int32` 0.29 -> 0.28, `parity_structure_heavy_vign`
  0.54 -> 0.53, `parity_structure_band_refa` 52.02 -> 52.01. On these fixtures, which carry no
  even non-radial term, the estimated `q` is the fit's noise, now divided out of the whole
  rings too. Recaptured with the owner's yes; the prototype keeps the old median on its whole
  rings. A C#-only call, like the rest.
- The goldens run in Romanian, the language the prototype spoke; the console's default is
  English since the same date, and `EnglishOutputTests` checks that each parity scenario prints
  the same numbers in English.

The two conventions kept for parity, `LargeScalePtp`'s top-left grid and the half-pixel centre
of known issue 5, are ADR 0016 and ADR 0013.
- On 2026-11-09 a FITS began to be read with the file's first row last, as Siril shows it
  (R-130, ADR 0094). The prototype read the file order; the fixtures are now written the way
  Siril writes a file (`FitsTestData.BuildFits`, bottom-up), so every scene is read as it was
  drawn and 37 of the 39 parity goldens are byte for byte what they were. The other two changed,
  with the owner's yes, in their four position-name lines alone, every figure the same:
  `parity_expo_cfa_bayerpat`, a BAYERPAT without `ROWORDER`, is named `GBRG` at `[0,0]` (R-044's
  contrast), and `parity_expo_cfa_bottom_up`, Siril's header, is named `RGGB`, as its NEF would be.
  The real masters did move, by 0.05 to 0.58 points on 17 of 36 cases (`validation.md`, History):
  a C#-only call, like the rest, on real files the prototype never read this way up.
- On 2026-11-09, later the same day, the geometry became symmetric about the frame's centre
  (R-131, ADR 0095): the geometric centre `((w-1)/2, (h-1)/2)` instead of the index `(w/2, h/2)`,
  every pixel in the tilt fit, tile grids laid about the centre, order-independent sums in the
  ring fit and mirror-exact azimuths; the synthetic fixtures moved to the geometric centre with
  it. The prototype's geometry was the index one, so this is a formula change the prototype never
  had, and every parity golden that holds a structure or light figure changed, with the owner's
  yes: the 15 structure scenarios (the corner spread, the azimuthal asymmetry, the residual, the
  tilt, the worst tile and the local spot, the illumination offset and its coordinates; the
  clean fixture reads corner spread 0.57 -> 0.00 %, residual 0.28 -> 0.05 %, offset 0.19 ->
  0.00 %, what a perfect flat should read), the 11 `--light` scenarios (the radial and plane
  components and the tiles used, from the centred background grid) and, in the `--expo`
  scenarios, the one line that names a position of the frame. The figures of these scenarios are
  no longer the prototype's; the depths, the verdict words outside the fixtures that sat on a
  band's edge, and the `--expo` percentages are. A C#-only call, like the rest. From here on the
  parity goldens pin the C# of 2026-11-09, and the confirmation they carry for the structure and
  light figures is that of the symmetry tests (`R131_*`), not of the prototype.
- On 2026-11-13 a pixel exactly on the line between two sectors of the azimuthal asymmetry
  began to count in both (R-131, ADR 0107). It happens only on a raster of odd width or
  height; each of the 39 parity fixtures has an even raster, so no parity golden changed, byte
  for byte, and a 40th scenario on an odd raster was added to reach the new branch. A C#-only
  call: the prototype put such a pixel on one side.
- On 2026-11-26 the `tiles used` figure of `--light` began to count the tiles the last fit was
  made on (R-030, ADR 0122, the review's CR-030). The prototype, and the C# after it, counted
  the mask made from the last fit's residuals, which no fit used. Only that count moved, in
  three parity goldens, recaptured with the owner's yes of that day: `parity_light_nebulosity`
  (1508 -> 1518 of 1764), `parity_light_overcorrected` (1680 -> 1696) and the six rows of
  `parity_light_series_sweeping` (1628, 1628, 1624, 1628, 1626, 1636 -> 1662, 1662, 1662, 1662,
  1662, 1672); no coefficient, radial or plane figure, verdict or exit code
  changed, in these or in the other parity goldens. A C#-only call.
