# Mode 4: exposure of a raw flat (--expo), the CFA order, the histograms and the camera preview

> Moved unchanged from CLAUDE.md on 2026-09-25 (ADR 0001), then cut on 2026-09-27 to what neither
> CLAUDE.md nor a decision record says (ADR 0051): the decision metric, the levels and the bands
> are ADR 0022, the channel order ADR 0023, the camera preview ADR 0024; this note keeps the
> histograms and a few mechanics. **Covers:** in full, `Analysis/ExposureBands.cs` and the
> `LevelHistogram` half of `Analysis/ExposureAnalyzer.cs`; by pointer, the rest of
> `ExposureAnalyzer.cs`, `CfaPattern.cs`, `Mosaic.cs`, `RawReader.cs`, `PreviewImage.cs`,
> `PreviewReader.cs`, `Report/ExposureReport.cs`, `Runs/ExposureRun.cs`.
> Cross-references such as "see X below" point at the sibling notes in this folder; the index in
> `README.md` here maps them. A change to the code this describes means this note is updated in
> the same task, or deleted with the decision it explains.

### 4. Exposure - `flatcheck flat_brut.fit --expo [--sky]`

ADR 0022 holds the whole of the decision: the split into the four Bayer positions and the 1.15
spread that makes a file CFA, the brightest channel as the limiting one, the median of the
central 20 % window against the global median, the `white` ladder guessed on a FITS and the
file's own levels on a raw (libraw's `color.maximum`, `black + median(cblack)`, and why both
black fields are read), the `--sat` / `--black` precedence, the sanity gate that refuses a
calibrated or debayered file, the bands with and without `--sky` and the `log2(57 / cenMed)`
correction (when its figure is printed for a flat that is too high is ADR 0114:
`ExposureReport.VerdictLines` leaves it out when it would show as less than a tenth of a
stop, which a burnt centre at, below or just above the target gives). Three mechanics it does
not spell out: the position index is `ch[(y&1)*2 + (x&1)]`,
a raw's levels reach the analyzer as an `ExposureScale`, and `ExposureAnalyzer.Analyze` refuses
a white at or below the black once the precedence is settled (R-041, the review's CR-007):
`Options` checks `--sat` against `--black` at the parse, and `RawReader` checks the file's own
pair, but neither sees an option against the other side's file value or guess (`--sat 100` on
a raw whose black is 150, `--black 8192` on a 12-bit FITS). The analyzer throws
`InvalidOperationException` with `ExposureReport.ImpossibleScale`, which names both values and
the `ScaleOrigin` of each; the console prints it and exits 1, as for the reader's own refusal.

#### The channel order

ADR 0023 holds it: a position is named only from `filters` + `cdesc` (libraw) or `BAYERPAT`
(FITS, shifted by `XBAYROFF` / `YBAYROFF` through `CfaPattern.Shift`), then put in the raster's
row order by `CfaPattern.ForRowOrder`, else `CFA[y,x]`; the Tokina sky-flat finding, libraw's
index-3 trap on Nikon (`FC` gives 0/1/3/2 into `"RGBG"`), and why no figure depends on a name.
On a raw, `RawReader` copies the visible area out of libraw's buffer, skipping the masked
margins, and `CfaPattern.FromLibRaw` reads the mask at rows 0 to 1 and columns 0 to 1 with no
offset: libraw's `filters` already starts at the visible area's first pixel (ADR 0123 quotes
the three places of its source). The margins belong to the copy, not to the colour.
The mechanics behind the row rule (ADR 0094): `BAYERPAT` describes the sensor's top-left corner
seen top-down, and `FitsReader` puts the file's first row last (R-130), so a `BOTTOM-UP` file,
Siril's, comes out as the sensor seen top-down and keeps the pattern as written at any height,
while a `TOP-DOWN` or silent file of even height has an odd sensor row at raster row 0 and the
phase moves by one row (R-044). Until 2026-11-09 the rows were read in file order and the shift
went the other way, on `BOTTOM-UP` alone. Guards: `CfaPatternTests`, the `R044_*` tests of
`FitsReaderTests`, the `expo cfa BAYERPAT` and `expo cfa BOTTOM-UP` parity scenarios (the
first without `ROWORDER`, named `GBRG`; the second with it, named `RGGB`).

#### A raw that is not a Bayer mosaic

The split by parity means something only on a 2 x 2 mosaic. libraw's mask says when a raw is
not one, and `RawReader.MosaicOf` keeps that on the frame as `LoadedFrame.RawMosaic` (the same
three special values `CfaPattern.FromLibRaw` gives no order for). `ExposureRun.RefuseUnlessBayer`
asks it right after the load and throws `ExposureReport.NotBayer`, so the analyzer and its
sanity gate never see such a frame: on X-Trans the four parity parts hold the same mix of
colours, the spread is 1.000, and the gate's "debayered, saved from Siril" would be the answer
(R-042, ADR 0124). The reader does not refuse: `--histeq` shows the frame, and the metadata
read never decodes it. A FITS carries no such mask and passes as before.

#### The histograms

Each channel also carries two distributions - the whole channel, and the same central 20%
window the verdict is read from - as `LevelHistogram`: 200 bins of 0.5% on the *percentage*
axis, clamped at both ends so a saturated tail stays visible in the last bin rather than
falling off. The axis is deliberately the one the verdict lives on, so `ExposureBands`
becomes intervals on the chart directly.

They are filled in the loops the analyzer already ran, and **nothing existing moved**: the
brightest channel's centre list is still the one `CentreMedianPct` and `CentreClipPct` come
from, bit for bit. The other three windows are new work and cost 3 x 4% of the frame.

The window normalises each curve to its own peak (the centre window holds 4% of a channel's
pixels; on a shared scale the curve that decides would be a flat line). **The chart never
votes** - it explains where the deciding number came from. The console prints none of this.

#### The camera's preview

ADR 0024 holds it: the gap between the raw and the camera's screen (29.0 % against 81.2 %,
32.1 % against 98.0 % on two library sky flats), how `RawReader.Decode` picks the preview from
libraw's thumbnail list, why decoding is opt-in and the console never decodes, the measured cost
of the three decode paths, no ICC transform (ADR 0010), why the preview side has no bands and no
verdict (the power-law fit that predicts over 100 %), what the comparison pairs, and what
`ScreenReading` claims. Two mechanics it does not spell out:

- `d.ThumbnailList` (count, and per entry format, size, flip) is metadata already marshalled,
  so the rule runs without unpacking anything; only the winner is unpacked, while the file is
  open.
- `ExposureReport.ScreenComparison` reads the colour off `Channels[i].Colour`, never off
  `Cfa`: a raw judged `!IsCfa` has a single "mono" channel while `Cfa` may still be set.
