# 0119. A depth that rounds to zero reads 0.00 in --against, without a sign

Date: 2026-11-26
Status: accepted 2026-11-26

## Context

ADR 0092 made "no minus on a zero" the rule of every report but `--light`'s: a signed
difference that rounds to zero reads `+0.00`. R-129 lists the places, and `--against` is not
among them. Its depth figures are not written with `Numbers.Signed`: `AgainstReport.Stops`
formats them with a plain `F2`, so a positive depth carries no plus (`0.30 stops`) and a
negative one its minus (`-0.30 stops`), under a paragraph that says "plus = A darkens more
toward the corner than B".

The review of 2026-11-13 (CR-027) left to the owner whether a zero there is a defect. Measured
on 2026-11-26 with two generated flats 0.003 stops apart:

```
    vignetting centre->corner 0.46 stops        0.46 stops        -0.00 stops [PERFECT]
    depth     : PERFECT: -0.00 stops = 0.2 % error in the corner of the calibrated light,
    The verdict is the worse of the two. Two correct flats of the same lens give PERFECT and 0.00 stops.
```

## Decision

The owner's choice of 2026-11-26: in `--against` a depth that rounds to zero at the two
decimals shown reads `0.00`, whichever its sign was; every other figure keeps its form.
`AgainstReport.Stops` asks `Numbers.RoundsToZero`, the helper ADR 0092 gave the local spot, so
the three cells of the vignetting row, the verdict's depth line and the Sintetic tab's table,
which takes the same rows, agree. R-129 names `--against` and its form.

## Alternatives rejected

- **A sign on every difference, as in the structure report** (`+0.00`, `+0.30`, `-0.30`). It
  would match the paragraph's "plus = A darkens more", but it changes every line of the
  difference column and the sentence under the verdict, which says `0.00 stops`, for a defect
  that is one character on a zero.
- **Leave it.** The line contradicts the sentence two lines below it, on the very case that
  sentence describes: two correct flats of the same lens.

## Consequences

- No golden line changes: the one `--against` golden compares flats 0.30 stops apart.
- The depths of A and of B go through the same function, so a frame with no vignetting at all
  reads `0.00 stops` too, not `-0.00 stops`.
