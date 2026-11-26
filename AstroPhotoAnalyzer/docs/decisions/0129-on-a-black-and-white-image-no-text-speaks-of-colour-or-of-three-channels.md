# 0129. On a black-and-white image no text speaks of colour or of three channels

Date: 2026-11-26
Status: accepted 2026-11-26
Supersedes: 0018 in part (the note on a mono image); 0128 in part (the note's texts and evidence on a mono image)

## Context

A mono image has one channel. Section 3 opens with `A black-and-white image: it has no colour
tint to measure`, and some labels of the Tones tab already say `the only channel`. Five texts
still spoke as of a colour image (CR-028 of the code review of 2026-11-13):

- the note for the flagged edges (ADR 0018, ADR 0128) said `but without a colour of their own`,
  with the evidence `all the channels change alike, so it is not a colour`. With one channel
  nothing is compared, and "most likely the object itself" loses its ground: on a colour image
  it rests on a glow from the horizon or from light pollution having a colour, which a
  mono image cannot show;
- Appendix E's first line, and the Colour tab's first row, read `the background, one channel
  (0..255)`: the bare name, where the rule "Fundal names one thing" asks which of the two
  measurements of the background is shown;
- the Tones tab's row `Channel means (0..255)`, with one value, was explained as `How bright
  each channel (red, green, blue) is on average ... When the three differ, the sky has a tint`;
- the row `Landmarks on the only channel (0..255)` was explained as shares `of the green
  channel's pixels`.

## Decision

On a mono image:

1. The note for the flagged edges says nothing of a colour, in any of its three directions
   (`Recommendations.MonoEdges`). A brighter edge reads `it may be the object itself (the Milky
   Way entering a corner, say) or a difference in the background, and a black-and-white image
   has no colour to tell the two apart`; a darker one keeps the explanation of ADR 0128. The
   evidence ends `a single channel, so it cannot be said whether it is a colour`. The note
   stays at Ok level.
2. Appendix E's first line and the Colour tab's first row are labelled `background colour, one
   channel (0..255)` / `culoarea fundalului, un singur canal (0..255)`: the name of the
   measurement, the one its appendix and its tab carry.
3. The Tones tab's mean is labelled `Mean brightness (0..255)` / `Luminozitatea medie
   (0..255)` and explained as `How bright the image is on average ...`, without the sentence on
   a tint; the landmarks are shares `of the pixels`.

A colour image keeps every one of its texts.

## Alternatives

- **Keep "most likely the object" on mono, drop only the words on colour.** Put to the owner
  on 2026-11-26 beside the chosen one. It keeps a conclusion whose reason is gone.
- **`brightness of the clean sky, the only channel` for the label.** Put to the owner the same
  day. It avoids "colour" on an image without one, but gives the background a third name
  beside "Background level" (Tones) and "Background colour" (Colour), which is what ADR 0013
  forbids.

## Consequences

- The wordings are the owner's choice of 2026-11-26, shown old and new side by side (the rule
  "Plain words"). The mono text for edges of both directions joins the two approved
  ones; it was shown to the owner after the review of the branch and kept.
- The goldens `mono-png8.txt` and `mono-png8.en.txt` change by their Appendix E line.
- Left as it is, and added to the review list as CR-087 for the owner: on mono the Colour tab's
  first row is still described as "the middle value of each channel" and as "what colour it
  has". The guide under the region table is one text for every image and ends with its own
  paragraph for black and white, so it is not part of this.
