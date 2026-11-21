# 0120. The noise after the re-stretch changes in percent, not by a factor

Date: 2026-11-21
Status: accepted 2026-11-21

## Context

Section 5 of the report says what the recommended re-stretch does to the noise left in the sky:
the noise is multiplied by the curve's slope at the background, gamma x background^(gamma - 1)
(R-095). One sentence served both directions, with the slope as the factor: `the noise grows by
~1.36 times` and `the noise shrinks by ~0.82 times`, `zgomotul creste de ~1.36 ori` and
`zgomotul scade de ~0.82 ori`. For a slope under 1 the words say the opposite of the figure:
"scade de 0.82 ori" reads as divided by 0.82, which would be more noise, while the figure after
it, `to ~0.86 levels` from 1.05, is less. The code review of 2026-11-13 (CR-017) found it on
the mono console snapshot.

The Editare Curbe tab says the same kind of thing under every suggested curve, and since ADR
0101 it says it in percent: `the noise in the sky grows by 26 %`, `drops by 14 %`
(`CurveTexts.GrowsOrDrops`).

## Decision

The owner's choice on 2026-11-21, of three wordings shown side by side: percent, in both
directions, with the words of the curves tab.

- `; after you redo the stretch to 0.15, the noise drops by 18 % (how steeply the curve climbs at
  the background), to ~0.86 levels`, or `grows by 36 %`.
- `; dupa ce refaci stretch-ul la 0.15, zgomotul scade cu 18 % (cat de tare urca curba in dreptul
  fundalului), la ~0.86 niveluri`, or `creste cu 36 %`.

The percentage is the slope's distance from one, at no decimals, written by
`CurveTexts.GrowsOrDrops`, which `Recommendations.Denoise` calls: one wording for a change in
percent, in one place. The figure in levels after it stays, with its two decimals.

## Alternatives rejected

- **Say what is left** (`the noise falls to ~0.82 of what it is now`), the growth staying a
  factor: two forms for one figure, and neither is the one the curves tab uses.
- **The inverse factor** (`shrinks ~1.22 times`): right, but a second figure to work out from
  the first, and still two ways of saying a change in one window.

## Consequences

- The eight console snapshots that carry the sentence change that one line each (the clean
  canvas scene, the dark scene with and without a WCS, the mono PNG; English and Romanian).
- A change under half a percent reads `grows by 0 %`, as under a curve.
- `known-limitations.md` and the README do not quote the sentence.
- Guard: `R095_TheDenoiseFigureAfterTheReStretchSaysWhetherTheNoiseGrowsOrShrinks`, which ties
  the percentage to the slope of the recommended row.
