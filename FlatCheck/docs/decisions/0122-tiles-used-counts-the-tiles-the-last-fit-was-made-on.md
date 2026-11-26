# 0122. "Tiles used" counts the tiles the last fit was made on

Date: 2026-11-26
Status: accepted 2026-11-26

## Context

`LightAnalyzer` fits the tile backgrounds four times. Each round fits on the tiles the round
before kept, then makes a new mask from its own residuals (one-sided, 2.5 sigma). The figures
printed come from the fourth fit, made on the fourth mask; `KeptTiles`, printed as `tiles
used ... (the rest = nebulosity/stars, rejected)`, counted the fifth mask, made after that fit
and used by none. The review of 2026-11-13 found it (CR-030).

The Python prototype counted the same way, so the count is in the parity goldens (ADR 0047,
R-098). Measured on 2026-11-26 with the count taken from the fourth mask:

| Where | Counted before | The last fit's mask |
|-------|---------------:|--------------------:|
| a real calibrated light, `pp_light_00001.fit` of the mismatched-flats set | 1032 / 1080 | 1038 / 1080 |
| the same set, `pp_light_00080.fit` | 1045 / 1080 | 1049 / 1080 |
| `parity_light_nebulosity` | 1508 / 1764 | 1518 / 1764 |
| `parity_light_overcorrected` | 1680 / 1764 | 1696 / 1764 |
| `parity_light_series_sweeping`, its six frames | 1628, 1628, 1624, 1628, 1626, 1636 / 1764 | 1662, 1662, 1662, 1662, 1662, 1672 / 1764 |

The radial figure of the two real lights is the same both ways (+10.34 %, +11.73 %): the
coefficients do not depend on which mask is counted.

## Decision

The owner's choice of 2026-11-26: the count is the last fit's mask, and the parity goldens'
changed lines are recaptured. The clip loop is `LightAnalyzer.FitBackground`, which returns the
coefficients of the last fit together with the mask that fit was made on; `KeptTiles` counts
it. The owner's yes for the recapture, which the rule "Golden files" asks for, was given with
the choice; `python-parity.md` records the divergence.

## Alternatives rejected

- **Leave the count and reject the finding**, since the prototype confirmed it. The figure
  is informative, but its label says "used", and it is the one number of the block that
  described a state the fit never had.
- **A fifth fit on the last mask**, so that the count stays and the figures follow it. It
  changes every radial and plane figure of the mode, the prototype's included, to fix a
  count.

## Consequences

- The count rises wherever the clip was still moving in the fourth round, and stays where it
  had settled: by 4 and 6 tiles of 1080 on the two real lights, by 10 and 16 of 1764 on the two
  single-frame fixtures, and by 34 to 38 of 1764 on the frames of the sweeping series, whose
  strong sky gradient keeps the clip moving longest.
- Three parity goldens and one ordinary golden pair (`light_series_undetermined`, in both
  languages) changed in that count alone.
