# 0128. A neutral edge darker than the sky gets the darkening's explanation

Date: 2026-11-26
Status: accepted 2026-11-26; the note's texts and evidence on a mono image superseded by 0129
Supersedes: 0018 in part (the explanation of a neutral region darker than the sky)

## Context

ADR 0018 gave the flagged edge regions whose channels move together one note at Ok level: a
neutral brightening is most likely the object itself, the Milky Way entering a corner. The
note's first words followed the direction (`Some edges are brighter ...` when every such edge is
brighter, `Some edges differ ...` otherwise), but its explanation was one (CR-029 of the code
review of 2026-11-13). Four corners six levels under the sky on every channel, what a flat that
under-corrects leaves, read `Some edges differ from the rest of the sky ...: most likely it is
the object itself (the Milky Way entering a corner, say)`. The Milky Way does not darken a
corner. The coloured branch of the same method already names a region under the sky on every
channel a darkening, dust at the frame's edge or a difference in brightness left over (ADR
0056).

No reference image has a flagged neutral edge darker than its sky, so the case is shown on
built frames only (`R093_ANeutralEdgeDarkerThanTheSkyGetsTheDarkeningsExplanation`).

## Decision

The note keeps its level, Ok, and takes one of three texts by the direction of the flagged
neutral edges, the mean of an edge's differences from the sky saying which way it goes
(`Recommendations.NeutralEdges`):

- **all brighter**: the text of ADR 0018, unchanged;
- **all darker**: `Some edges are darker than the rest of the sky, but without a colour of their
  own: it may be dust at the edge of the frame, which is part of the object, or a difference in
  brightness left over (vignetting, the edge of the background correction), which is corrected
  on the linear data (GraXpert); look at the edges before you correct anything.`
- **some of each**: `Some edges differ from the rest of the sky, but without a colour of their
  own: a brighter one is most likely the object itself (the Milky Way entering a corner, say); a
  darker one may be dust at the edge of the frame or a difference in brightness left over
  (vignetting, the edge of the background correction); look at the edges before you correct
  anything.`

The evidence is unchanged: the edges with their differences, the threshold, and that the
channels change alike.

## Alternatives

- **Attention for a darker neutral edge**, as the coloured darkening has. Put to the owner on
  2026-11-26 beside the chosen one. It would change the verdict and the exit code of such
  images on no measured case: the tool cannot tell dust, which belongs to the object, from
  vignetting left over, and ADR 0018 keeps a neutral departure a note for that reason.
- **One text that names no cause** (`look at the edges`). It would drop the one thing the note
  can say with some confidence, that a neutral brightening is usually the object.

## Consequences

- The wordings are the owner's choice of 2026-11-26, shown old and new side by side (the rule
  "Plain words").
- No golden file holds the note, so none moves.
- R-093 names the three texts; `docs/design/recommendations-and-report.md` and the README's
  paragraph on the edges say what a darker neutral edge is taken for.
- The Colour tab's guide said the same of every neutral edge, `the edge is most likely the object
  itself (the Milky Way entering the corner)`. Its paragraph "Coloured or neutral" gives both
  directions too: `brighter than the sky, it is most likely the object itself ...; darker, it
  may be dust at the edge of the frame or a difference in brightness left over (vignetting)`
  (found by the review of the branch; the owner's yes of 2026-11-26 to the wording; R-116).
