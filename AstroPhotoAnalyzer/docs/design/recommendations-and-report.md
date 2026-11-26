# Recommendations and the report

> Moved unchanged on 2026-10-02 (ADR 0001) from `docs/specification.md` §6 and §8. The
> behaviour is stated with IDs in `../requirements.md` (R-090 to R-101); the evidence rule and
> the verdict order are ADR 0011, the invariant formatting ADR 0021. **Covers:**
> `AstroPhotoAnalyzer.Core/Report/`. A change to the code this describes means this note is
> updated in the same task, or deleted with the decision it explains.

## Recommendations (`Report/Recommendations.cs`)

`Recommendation(Topic, Verdict, Text, Because)`; the constructor refuses an empty
`Because`. A `Because` may hold `Fmt.Strong(part)`, `**part**`, the core's one piece of
markup, for a figure the eye must catch (ADR 0063); `ReportWriter` and `CurveTexts.EvidenceRows` (the
curves tab's paper checks) write it through `Fmt.Plain`, which strips the marks, and the
window's Raport tab renders them bold (`Emphasis`). The texts and their `Because` are in plain words
(the rule "Plain words", ADR 0073): every figure and threshold stays, the words for the method go.
A Romanian count before its noun goes through `Fmt.RoCount`, which adds the "de" the language
wants from 20 on and at every hundred ("64 de stele", "16 stele", "419 zone"); the English texts
never call it. A count that can be one goes through `Fmt.Count`, which takes the words for one
and for more in both languages, so that a participle or a verb beside the noun agrees ("1 stea
masurata", "5 stele masurate"), and calls `Fmt.RoCount` for the plural (R-189, ADR 0119);
`ReportWriter`'s `Clouds`, `Stars` and `SmoothAreas` are three such counts, and the window
shows `Stars` on the Rezolutie tab's zone rows and `SmoothAreas` on the Export tab's row. Two
places write their one by hand, because the helper's shape does not fit: section 1 names its
tiles with an article ("in the only small area", "in singura zona mica"), and Appendix D's
Romanian line has the figure between the noun and its participle ("stele: 1 masurata"). The
counts still written without the helper that can be one on unusual input are CR-083 of the
review list. Verdicts are monotone `Ok < Attention < Problem`; a section's verdict is its
maximum, the overall verdict the maximum of all. Topics in decision order: Format,
Background, Colour, Size, Denoise, Warnings.

| topic | condition | verdict | text (gist) |
|---|---|---|---|
| Format | source > 8 bits | Ok | send TIFF 8-bit LZW (size); 16 -> 8 is rounding (mean/max) |
| Format | source 8 bits | Ok | send TIFF 8-bit LZW; nothing to convert |
| Format | q100 row exists | Ok, or Attention when not `Acceptable` or > `JpegOverThresholdWarnPct` (5 %) samples over 2 | if only JPEG: q100 4:4:4 (size, errors, where they sit; "in the dark sky" when the mean level of affected samples < 64) |
| Format | `JpegResult.TooLarge` (a side over `JpegMaxSidePx`, ADR 0113) | Ok | in place of the q100 line: a JPEG cannot hold the image, send the TIFF (the image's size and the format's limit) |
| Format | plateau known and the share of the frame with a visible step at the reference row's dpi over `PlateauFlatFrameWarnPct` (0.1 %, ADR 0060) | Attention | banding risk: send 16-bit or dither (the share and the threshold in `Fmt.Strong` marks, then the average plateau, ADR 0087, and where it was measured) |
| Format | plateau known and the share at or under it | Ok | no visible banding: flat steps on too little of the frame (the same because) |
| Format | plateau unknown and `BandingRisk` | Attention | banding risk from sigma alone |
| Background | the as-is dust at or above paper black and the as-is sky at or above L\* 15 | Ok | print-safe as is; "il poti cobori pana la <row>" when the recommended row is lower, or the row just below and what fails there (the dust under paper black, or the sky under L\* 15) when the as-is row is the recommended one |
| Background | the as-is sky under paper black | Problem | the sky and the dust would print the same black; redo the stretch to the recommended row (its simulated dust and sky, the exact target), or "no target of the simulation (up to 0.20)" with the exact target or "nici macar la 0.60", pointing at Appendix B ("lista lor e in Anexa B" when the catalogue named clouds, "vezi Anexa B" otherwise) |
| Background | only the dust under paper black | Attention | the clouds would print pure black; same fix text |
| Background | the dust at or above paper black, the as-is sky under L\* 15 (ADR 0029) | Attention | the paper separates the sky from black, the eye in room light barely; re-stretch to the recommended row (its simulated dust and sky, the target at which the sky reaches L\* 15) |
| Colour | mono | Ok | nothing to measure |
| Colour | `HasCast` | Attention | green/magenta/warm/cool cast (whichever metric is larger); neutralise on linear |
| Colour | no cast | Ok | neutral background |
| Colour | each flagged **coloured** region | Attention | warm (R > B + 3) / cool (B > R + 3) / greenish / other; fix on linear or keep as composition |
| Colour | flagged **neutral** regions | Ok (one note) | brighter than the sky: most likely the object; darker: dust at the frame's edge or a difference in brightness left over; some of each: both (ADR 0128); on mono, without a word on colour, and a brighter one may be the object or the background alike (ADR 0129); look at the edges before correcting |
| Size | stars `Insufficient` | Attention | no real resolution: the pixel-grid rule (physical floor from the given distance, else the 180 dpi convention), how far the file reaches (the widest width of the list that passes, oversize or not, ADR 0126) or that the smallest width misses it; a file limit, not a detail one; no size recommended; asks for a distance when none |
| Size | explicit distance, the reference row passes and is oversize (every width of the list is) | Ok | no size is recommended; add widths up to 100 cm (ADR 0126) |
| Size | explicit distance, recommended row passes | Ok | recommended size, outer size (named by the passepartout and the frame that are there, left out with neither, ADR 0127); FWHM, effective detail, star mm, point distance, the given distance |
| Size | explicit distance, no row passes | Attention | "discs at any listed size from that distance; the smallest minimises it; try smaller widths or a larger distance" |
| Size | natural distance, rows pass, the reference row oversize (every width of the list is) | Ok | "no size is recommended without a distance, and every width of the list is over 100 cm; equally sharp at any size; choose by the wall; give a distance and widths up to 100 cm" (ADR 0126) |
| Size | natural distance, rows pass | Ok | "no size is recommended without a distance: up to <largest> cm the image is equally sharp at its natural distance, choose by the wall; give a distance if viewed from close" |
| Size | natural distance, rows fail | Attention | "slightly discs at any size; the smallest minimises it; give a distance" |
| Size | `SoftCorners` | Attention | do not enlarge the whole frame; consider a crop |
| Size | crop `Needed` | Attention | what the target cuts, each side named when they differ (`ReportWriter.CropCutText`) |
| Size | any oversize row passes | Ok | above 100 cm glass/weight/transport are the limit; the evidence says enough detail with stars, enough pixels without (ADR 0126) |
| Denoise | noise `Insufficient` | Attention | not enough flat sky |
| Denoise | `BandingRisk` | Attention | denoise pressed too hard for print; target 0.8-1.5; sigma after the recommended re-stretch (x the curve's slope at the background), its change said in percent by `CurveTexts.GrowsOrDrops`, the curves tab's words (ADR 0120). When the plateau is known and not visible at the reference row's dpi (the Format row that says no visible steps), the sentence says the denoise is stronger than print needs and that section 1 found no visible steps, with no banding warning; the verdict and the evidence are the same (ADR 0117) |
| Denoise | `UnderDenoised` | Attention | visible at 100 % on screen, not on paper |
| Denoise | `GoodForPrint` | Ok | exactly where it should be |
| Denoise | otherwise | Ok | acceptable |
| Warnings | `IsUpscaled` | Attention | 8 bits in disguise |
| Warnings | no ICC, not a FITS | Attention | export with sRGB embedded |
| Warnings | no ICC, a FITS | Ok | normal for a FITS; include sRGB in the export (ADR 0123) |
| Warnings | ICC not sRGB | Attention | tell the lab; L\* assumed sRGB |
| Warnings | reader note | Ok | the note |

The noise-after-restretch figure: slope = gamma x bg^(gamma - 1) at the measured
background, sigma_after = sigma x slope.

## The report (`Report/ReportWriter.cs`, `Report/Fmt.cs`)

`WriteFull` = banner (`AstroPhotoAnalyzer <version>`, copyright) + body; `WriteBody`
alone is what the console prints after its own banner. `SaveFull` puts `WriteFull` in a file
whole or not at all through `AtomicFile.Write` (`input.md`, "The writer": the probe of an
existing target, the temporary file beside it, the move, the delete); the console's `-o` and
the window's save both go through it, and each tells the exception its own way. Body layout:

```
Fisier: <path>
  <format> <bits> <RGB|mono>, W x H (MP), <compression>, <MB>, <ICC>
  Mediu: <name> (Dmax, negrul hartiei L*). Distanta de privire: <m | 1.5 x diagonala printului>.

VERDICT: <OK|ATENTIE|PROBLEMA>

1. Formatul de trimis  [verdict]
   <-|!|!!> <text>
     fiindca: <because>
... sections 2-6, "(nimic de semnalat)" when empty

Anexa A. Tonuri        means, % below 32/64, percentiles, L* line
Anexa B. Simularea     table: target (as-is among the grid, "(dat)", "*"), gamma, L* praf, L* cer, negru pur (% patches), % below 15, % above 50, print-safe
                       (`SimulationHeaderFor` and `SimulationLine(row, kind)` write the same table with a range in brackets after the two L* figures, and
                       `RangeNote` the note for under it, for the window's "Show intervals" list alone: the report always asks for `RangeKind.None`, R-046);
                       the footer, the definition line (dust, sky, method), the exact-target line (at Dmax, Dmax -/+ 0.1, the Dmax from which the as-is dust reaches paper black, with the sky's caveat under L\* 15: `ReportWriter.DustDmaxText`),
                       the cloud table (name, patches, L*, target), the darkest DustCloudReportRows of them;
                       every target goes through ReportWriter.TargetText: the value, or a bound at the ladder's
                       ends, "<= 0.05" (even the lowest step already reaches paper black) and "> 0.60" (none does)
Anexa C. Export        TIFF size; JPEG table; rounding; stress; plateau
Anexa D. Rezolutie     stars, regions, size table with "*" on the recommended row, or a note on why there is none
                       (without a distance its second line asks for a distance, and for widths up to 100 cm too when every width of the list is over the limit, ADR 0126)
Anexa E. Culoarea fundalului  background colour (R/G/B), the two level figures, L*, a*, b* and the chroma (the cast's verdict, ADR 0057), and which pixels gave it (`BackgroundResult.SourceText`); the eight regions with deltas, "!" when flagged
Anexa F. Parametri     every parameter as used
```

Every number with decimals goes through `Fmt` with `CultureInfo.InvariantCulture` spelled out
(`F0..F4`, `S1` signed, `Level`, `Dmax`, `Pct`, `Mb`); NaN prints as `n/a`. A value the user
gave goes through `Given` (a width, the passepartout, the frame) or `Given1` (the viewing
distance, at least one decimal): up to fifteen significant digits and never an exponent, so the
report never rounds a parameter the figures were computed on (R-101, ADR 0125). Integers go through
`Int` and `Dim`, or are interpolated as they are (some counts, thresholds in levels or pixels,
the seed), which relies on both applications running in the invariant culture. This is what
makes the window's saved file byte-identical to the console's output on any Windows culture
(`CultureTests`). Every text is a pair, English and Romanian without diacritics, picked by the
interface language (`language.md`); the numbers are the same in both. The format is pinned by
the golden tests, in both languages: change it on purpose, re-approve, read the diff.

### The Editare Curbe tab's sentences (`Report/CurveTexts.cs`, ADR 0032)

Not part of the report: the console prints none of it. The file holds every sentence the
Editare Curbe tab shows, so that the window writes none: the evidence lines of a suggestion
(`EvidenceLines`: the points, the five L\* before and after, the noise gain, the clipped
share, the paper checks, the gamut figure or the note that explains its absence), the two
paper checks as `Recommendation`s with a `Because` (`PaperChecks`: the background too low for
paper, which sends to the stretch; the noise after the gain over `NoisePrintHiLsb`), where the
anchors came from, why nothing is suggested, the proposed file name and the `HISTORY` text of
the saved FITS (one piece per card, at most 70 characters, the points as `x y` pairs). For the
dust move (R-184, R-185, ADR 0101) it also holds the refusals the box shows beside it
(`DustMove...`), the four lines a moved curve adds (`DustLines`: where the dust went, then
three figures in percent through `GrowsOrDrops`), the sentence under the evidence in its three
forms (`Footnote`: no move, the dust put on paper black, the dust moved towards it when the move
stopped short), the note of the curve window's extra rows, each explained only on a curve that
has it, and the `HISTORY` piece that says the dust was put on paper black, or moved towards it.
The first paper check of a moved curve is on the sky alone, unless the dust ended more than
`CurveDustAimTolerance` under paper black, when it stays and names where the dust got. The
second, on the noise, fires only when the curve is the cause: the noise as it is at or under
`NoisePrintHiLsb`, and over it after the gain (ADR 0101). The noise of the sky is a percentage on every curve
(`GrowsOrDrops` on the gain); only the paper check on the noise keeps the level scale, its
threshold being the Denoise tab's.

### The Culori pentru hartie tab's sentences (`Report/GamutFitTexts.cs`, ADR 0083)

Not part of the report either. The names and the one-line helps of the three variants, the
evidence rows of a variant (the shares before and after, the pixels changed and what they lose,
where the fit stops and where the warning starts, with both limits interpolated, shown only
when more pixels changed than the warning marks (R-187), the dark share, the tone out of reach
as a warning, the recipe for a hand-made mask, whose share is of the colours past the limit the
fit stops at), the
proposed file name (the input's kind), the `HISTORY` cards of the saved FITS and the
description tag of the saved TIFF, the note under the gallery; the figures come from
`paper-fit.md`'s records. The words median, percentile, chroma and knee never appear in them
(`GamutFitTabTests` checks three).
