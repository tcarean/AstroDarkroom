# 0082. Check 7's warning gives an edge by its two parts, and says rows or columns

Date: 2026-11-27
Status: accepted 2026-11-27

## Context

Check 7 (R-040) is `ATENTIE` when the master's fixed banding passes `Th.BandingAdu` or the leak
map's largest offset from the centre passes `Th.LeakAdu`, and its words are to name what
exceeds. Since R-029 the offset of an edge is split, when the series warmed enough, into a glow
part that grows with the warming and a constant part, and `PatternVerdict.GlowAdu` holds the
glow part alone. The verdict's words tested that part again; the verdict itself is on the whole
offset. The code review of 2026-11-13 (CR-037, `confirmed`) followed R-029's own example, an
edge brighter by the same amount in every dark: the offset is over the limit, the glow part is
near 0, neither clause of the words applies. Run on 2026-11-27 on eight synthetic darks warming
0.8 to 1.2 whose left edge is 3 ADU up and fades over 64 columns, with flat biases (offset
+2.19, glow under 1, banding under 2), the row read `ATENTIE: ; fara dark-uri, desenul acesta
ramane in lights`.

The same words had a second slip (CR-038, `confirmed`). The banding figure of the verdict is the
larger of the rows' peak to peak and the columns', and the words said `intre cel mai luminos si
cel mai intunecat rand` whichever held it. Run the same day on four synthetic darks with every
eighth column 5 ADU up, the verdict read `benzi fixe de 10.64 ADU intre cel mai luminos si cel
mai intunecat rand` under a `benzi fixe` row whose rows were quiet. The OK line spoke of rows
only too, though the limit is held against both.

## Decision

The owner approved the texts on 2026-11-27, with the plan
(`docs/plans/2026-11-27-fix-cr-036-to-cr-040.md`).

1. **The verdict stays as R-040 has it**, on the whole offset. No verdict changes.
2. **The words name the edge by its two parts**, when the offset is over `Th.LeakAdu` and the
   glow part is not: `ATENTIE: +1.26 ADU-eq la stanga fata de centru: partea care creste cand
   senzorul se incalzeste (glow) e +1.00, partea care nu creste e +0.30; verificarea 3 spune ce
   e`. The first figure is the split's glow, the one the `glow` row and check 3's `glow /
   constant` row print. The second is the split's remainder: what is left of the constant once
   the bias's own edge is taken out, the `raman` figure of check 3's row, and the constant
   itself without biases. With biases the offset is read on dark minus bias, and the split
   itself holds glow plus remainder against it (`LeakAnalyzer.EdgeSplitsOf`), so these are the
   two parts of the figure they follow. Check 3 holds the cause and the advice (R-029); check 7
   does not repeat them.

   The second review, of the commit that put this sentence in, found that it printed the
   constant where there are biases: over a bias that dips by 3 at an edge the darks dip by 1 at,
   it read `+1.91 ... (glow) e +0.13, partea care nu creste e -1.10`, a part of the other sign
   than its whole. With the remainder the same run reads `+1.83`. The words are as the owner
   chose them; the figure is the one they describe.

   The words the owner first approved with the plan said of the whole edge `care nu cresc cand
   senzorul se incalzeste, deci nu e glow`. The review of the branch showed, and a run
   confirmed, an edge that is partly glow: offset +1.26, glow +1.00, constant +0.30. Check 3
   read `creste cand senzorul se incalzeste (glow +1.00, constant +0.30): e glow-ul senzorului,
   dark-urile raman bune` and check 7, three sections down, `nu e glow`. Asked which of the two
   is right, the owner was shown that the split measures both parts and that the new sentence
   was the wrong one, and chose on 2026-11-27 the sentence that gives the two parts.
3. **The tail goes with what the sensor does.** `; fara dark-uri, desenul acesta ramane in
   lights` follows the banding or the glow. The part of an edge that does not grow with the
   warming may be light that got into the camera while the darks were taken; that light is not
   in the lights, so the tail would be false of it.
4. With banding over its limit too, the banding keeps its sentence and its tail and the edge
   comes last, after `; in plus, `.
5. A glow part over the limit keeps `glow de +3.00 ADU-eq`, and so does an offset no split could
   be measured on (too few frames, a series that did not warm), where the whole offset stands
   for the glow, as before.
6. **Rows or columns, by where the banding is.** The analysis says which of the two the worst
   figure is (`PatternVerdict.BandingOnColumns`: the columns' largest peak to peak above the
   rows'; a tie names the rows), and the words follow: `intre cel mai luminos si cel mai
   intunecat rand` or `intre cea mai luminoasa si cea mai intunecata coloana`. When both are
   over the limit only the larger is named; the `benzi fixe` row above the verdict gives both.
7. **The OK line says the limit holds for both**: `OK: benzile fixe raman sub 2.0 ADU intre cel
   mai luminos si cel mai intunecat rand, la fel si intre coloane, iar marginile sub 1.0 fata de
   centru`.

## Alternatives rejected

- **Not warning** (the verdict on the glow part where the split is measured): check 7 would
  read `OK: ... marginile sub 1.0 fata de centru` over an edge 3 ADU from the centre, and a
  verdict would change without a requirement asking for it.
- **Repeating check 3's cause here** (`e lumina intrata in aparat`): two rows to keep in step
  for one finding; check 3 is three sections up.
- **Calling the edge `not glow`, or `glow` when check 3's cause is glow**: either word is said
  of the whole edge and is false of a part of it whenever both parts are there. The split
  gives the two figures; the verdict prints them.

## Consequences

- The two parts do not add up to the offset to the last digit (`+1.00` and `+0.30` under
  `+1.26`): the offset is read on the master's map, the parts on a line through the frames. On
  eight frames an edge that is constant by construction reads a glow of about 0.1.
- The edge's sentence is one a `Pattern` warning could not print before. The OK line is in all
  ten golden texts, which change by that line each; nothing else in them moves.
- **Naming both directions when both are over the limit** was left out: the row above the
  verdict already gives the two figures, and the verdict stays one sentence.
- A glow part over the limit beside an offset under it (a glow of +1.5 over a constant of -0.8)
  is still named when the banding alone made the warning, as before.
