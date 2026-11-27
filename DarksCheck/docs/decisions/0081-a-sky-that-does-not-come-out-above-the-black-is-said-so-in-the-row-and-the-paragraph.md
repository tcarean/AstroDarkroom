# 0081. A sky that does not come out above the black is said so, in the row and the paragraph

Date: 2026-11-27
Status: accepted 2026-11-27

## Context

The ADU scale section sets 1 ADU against the sky of the session's lights (R-080): the `cer` row
gives the sky's level above the black and the noise of one light, the third paragraph says what
share of the sky 1 ADU is and what noise stays in the stack. The code review of 2026-11-13
(CR-036, `confirmed`) followed lights whose sky sits at the black or under it: very short
lights, narrowband ones, FITS lights, which carry no black and take the darks'. The row had no
test and printed `pe un light, cerul e la 0.0 ADU peste negru, cu 3.1 ADU de zgomot pe pixel`;
the paragraph asked for a sky above 0, found none, and fell to the text of a session without
lights: `sesiunea nu are lights ... Deschide sesiunea impreuna cu lights-urile ei`. One report
said both. Run on 2026-11-27 on synthetic lights with a sky of 0 and of -3 over the pedestal,
the row read `cerul e la 0.0 ADU peste negru` and `cerul e la -3.0 ADU peste negru`.

## Decision

The owner approved the texts on 2026-11-27, with the plan
(`docs/plans/2026-11-27-fix-cr-036-to-cr-040.md`).

1. **One test for the row and the paragraph** (`ScaleReport.SkyShows`): the sky comes out above
   the black when the figure the two print, the sky at one decimal, is above `0.0`. The test is
   on the figure as printed, not on the number behind it: a sky of 0.04 ADU prints `0.0`, and a
   text that then went on to `1 ADU e 2500.00 % din cer` would be the same contradiction one
   step further (the lesson of ADR 0078: compare what is printed).
2. **Under it, both say so**: the row `pe un light, cerul nu iese peste negru (0.0 ADU fata de
   el), deci 1 ADU nu se poate compara cu cerul; un light are 3.1 ADU de zgomot pe pixel (...)`,
   the paragraph `Fata de cer: pe un light al acestei sesiuni cerul nu iese peste negru (0.0
   ADU fata de el), deci nu se poate spune cat inseamna 1 ADU fata de cerul tau.` The figure in
   brackets is where the sky reads against the black, negative when under it.
3. **The noise stays.** The noise of one light and the stack's noise do not rest on the sky's
   level, so the row keeps the noise and the paragraph goes on with the stack's sentences, word
   for word those of a session whose sky shows. The `zgomot in master` row is untouched.
4. A session without lights keeps its row and its paragraph.

## Alternatives rejected

- **Giving the row the paragraph's test and both the text of a session without lights**: the
  session has lights, their noise is measured and check 9 judges the darks by it; saying there
  are none hides figures the report holds elsewhere.
- **Testing the number (`> 0`) in both places**: a sky between 0 and 0.05 ADU would print as
  `0.0 ADU peste negru` and a share of thousands of percent.

## Consequences

- The case where lights exist and none gives a noise (all fail to decode, or frames of one flat
  value) still reads `fara lights in sesiune`: that is CR-051 (c) of the same review, open.
- How large a share of the sky still reads `cam cat greseste in medie un flat` is CR-046, the
  owner's, open: a sky of 0.1 ADU gives `1000.00 % din cer`.
- No figure changes; `StackNoise` is as it was.
