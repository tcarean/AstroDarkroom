# 0124. The description of "Under L* 15" and the note under the histogram hold on every paper

Date: 2026-11-22
Status: accepted 2026-11-22
Supersedes: 0046 in part (the threshold's sentence of the note speaking only of the tones the paper still separates)

## Context

The Tonuri tab's row `Under L* 15 (the eye barely tells apart)` was explained with a fixed
text: "The paper still tells these tones apart, but the eye, in ordinary room light, almost
does not. The share includes the pixels under paper black." Both sentences assume that paper
black is under L\* 15. On canvas (Dmax 1.5), or with any Dmax under 1.72, paper black is above
it (L\* 20.7 on canvas): the paper tells none of the tones under 15 apart, and the share holds
only a part of the pixels under paper black. The histogram's note beside it was written to hold
on canvas (R-113); the row's description was not (CR-024 of the code review of 2026-11-13).
The review of this branch found that the note does not hold there either: its second sentence
said of everything left of the L\* 15 line that "the paper still tells the tones apart", and on
canvas all of that is under paper black (CR-085). ADR 0046 (its point 4), R-113 and the member's
own comment held that the sentence "speaks only of the tones the paper still separates"; the
words did not say so. The guide of the same tab made the claim a third time, in its paragraph
on the verdict: "the paper tells tones apart even lower, but a sky under L\* 15 looks almost
black in room light" (found by the review of the note's fix).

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

The note under the histogram takes the same words for the same fact (the owner's choice on
2026-11-22, of two shown beside the old one):

> Left of the red line everything comes out on paper as the same black. Left of the dashed
> yellow line (under L\* 15) the eye, in ordinary room light, almost cannot tell the tones
> apart, even where the paper still prints them differently. The histogram shows percentages
> of the pixels, counted on a reduced copy of the image.

> La stanga liniei rosii totul iese pe hartie cu acelasi negru. La stanga liniei galbene
> intrerupte (sub L\* 15) ochiul, in lumina obisnuita de camera, aproape ca nu mai deosebeste
> tonurile, chiar si acolo unde hartia inca le tipareste diferit. Histograma arata procente din
> pixeli, numarati pe o copie redusa a imaginii.

The guide's sentence, the owner's choice of the same day:

> Then the viewing matters: a sky under L\* 15 looks almost black in room light, even on a
> paper that prints darker tones apart, so it too is a caution, however deep the paper black.

> Apoi conteaza privitul: un cer sub L\* 15 se vede aproape negru in lumina de camera, chiar
> si pe o hartie care tipareste diferit tonuri si mai inchise, deci si el e atentie, oricat de
> adanc ar fi negrul hartiei.

The number stays `Thresholds.LowSeparationLstar` in all three (the rule "Explanation is not
diagnosis").

## Alternatives rejected

- **The same text without the sentence on the two rows**: the old text told the reader that the
  two shares overlap, which is worth keeping; only its direction was wrong.
- **Two texts, chosen by which threshold is lower**: a second text to keep true, for a
  distinction the reader does not need here.
- **The note's sentence without the paper** (`... the eye, in ordinary room light, barely tells
  the tones apart`): shorter, but the row and the note would then say one thing in two ways.

## Consequences

- No figure changes; the report does not hold this text.
- `R113_TheHistogramMarksPaperBlackAndTheVisibilityThresholdInEitherOrder` held the note's old
  sentence and asked for the same one on canvas; it holds the new one.
- Guards: `R113_TheUnderLowSeparationDescriptionHoldsOnCanvas`,
  `R113_TheHistogramNoteHoldsOnCanvas` (the note and the guide's sentence).
