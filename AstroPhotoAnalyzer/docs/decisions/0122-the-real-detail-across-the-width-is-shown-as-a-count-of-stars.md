# 0122. The real detail across the width is shown as a count of stars

Date: 2026-11-21
Status: accepted 2026-11-21

## Context

The Rezolutie tab's row `Real detail across the width` (`Detaliu real pe latime`) showed
`~1500 px`. The figure is `PrintSizeResult.EffectiveDetailPx`, the width in pixels divided by
the stars' width in pixels: a number of star widths, not of pixels. The row's own description
says so ("How many stars fit side by side across the width of the image"), and the report gives
the same figure as `~1500 stars fit side by side across the width`, in section 4 and in Appendix
D. The code review of 2026-11-13 (CR-019) left to the owner whether `px` was meant as
"effective pixels".

## Decision

The owner's choice on 2026-11-21, of three shown side by side: stars. The row shows `~1500
stars` (`~1500 de stele`).

The text is the core's, `ReportWriter.StarsAcross`, which section 4 and Appendix D now call for
the same words, so the tab cannot say the figure another way than the report.

## Alternatives rejected

- **No unit**, the description saying what it is: a bare figure beside rows in `px` reads as
  pixels.
- **Keep `px`**, as effective pixels: the description and the report would have to change
  instead, and "pixels the file really holds" is the idea the row exists to replace.

## Consequences

- The report's text does not change, so no golden moves.
- The two members keep their name, `EffectiveDetailPx` (`PrintSizeResult`'s and
  `StarResult`'s); they are internal, and their summaries say they hold a count of star widths,
  not of pixels (written after the review of the branch, which found one without a summary and
  the other saying "pixels of real detail").
- Guard: `R115_TheRealDetailRowCountsStarsNotPixels`.
