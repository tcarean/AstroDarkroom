# 0124. The description of "Under L* 15" holds on every paper

Date: 2026-11-22
Status: accepted 2026-11-22

## Context

The Tonuri tab's row `Under L* 15 (the eye barely tells apart)` was explained with a fixed
text: "The paper still tells these tones apart, but the eye, in ordinary room light, almost
does not. The share includes the pixels under paper black." Both sentences assume that paper
black is under L\* 15. On canvas (Dmax 1.5), or with any Dmax under 1.72, paper black is above
it (L\* 20.7 on canvas): the paper tells none of the tones under 15 apart, and the share holds
only a part of the pixels under paper black. The histogram's note beside it was written to hold
on canvas (R-113); the row's description was not (CR-024 of the code review of 2026-11-13).
(The review of this branch found that the note does not hold there either: its second sentence
says of everything left of the L\* 15 line that "the paper still tells the tones apart". That
text was not part of the entry; it is CR-085.)

## Decision

The owner's choice on 2026-11-22, of two wordings shown beside the old one. The description
says nothing about which of the two thresholds is lower:

> How many of the pixels, in percent, are under L\* 15. Tones this dark the eye, in ordinary
> room light, almost cannot tell apart, even where the paper still prints them differently.
> This row and the one above can count the same pixel. A large share means a sky that will look
> like a uniform patch.

> Cat la suta din pixeli sunt sub L\* 15. Tonuri atat de inchise ochiul, in lumina obisnuita de
> camera, aproape ca nu le deosebeste, chiar si acolo unde hartia inca le tipareste diferit.
> Randul acesta si cel de deasupra pot numara acelasi pixel. Un procent mare inseamna un cer
> care va parea o pata uniforma.

The number stays `Thresholds.LowSeparationLstar` (the rule "Explanation is not diagnosis").

## Alternatives rejected

- **The same text without the sentence on the two rows**: the old text told the reader that the
  two shares overlap, which is worth keeping; only its direction was wrong.
- **Two texts, chosen by which threshold is lower**: a second text to keep true, for a
  distinction the reader does not need here.

## Consequences

- No figure changes; the report does not hold this text.
- Guard: `R113_TheUnderLowSeparationDescriptionHoldsOnCanvas`.
